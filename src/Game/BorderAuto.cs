using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace NorasJalopyMods
{
    // Border automation: passport, fines and route choice happen by themselves. The passport and
    // the fine are handed over the way the player does it: the item goes into
    // DragRigidbody.isHolding1 and BorderLogic.ActionRelay (the window click) runs, so the game's
    // own flow (search, speech, gate) continues unchanged. docs/border-and-money.md.
    public static class BorderAuto
    {
        // Seconds the greeting or fine speech gets before the wallet is handed over anyway.
        const float SpeechWait = 6f;
        // Distance from the car to the border window within which a fine is paid.
        const float WindowRange = 25f;

        static bool? passport;
        static bool? fines;
        static bool? route;
        static readonly Dictionary<int, bool> handed = new Dictionary<int, bool>();
        static readonly Dictionary<int, float> walletSince = new Dictionary<int, float>();

        static bool Passport
        {
            get
            {
                if (passport == null) { passport = Settings.On(ModKeys.AutoPassport); }
                return passport.Value;
            }
        }

        static bool Fines
        {
            get
            {
                if (fines == null) { fines = Settings.On(ModKeys.AutoPayFines); }
                return fines.Value;
            }
        }

        static bool Route
        {
            get
            {
                if (route == null) { route = Settings.On(ModKeys.AutoRoute); }
                return route.Value;
            }
        }

        // Start of BorderLogic.Update (every frame, every border).
        public static void Tick(BorderLogic border)
        {
            if (!Passport && !Fines) { return; }
            try { Step(border); }
            catch (Exception e) { Settings.Log("Border automation: " + e.Message); }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Step(BorderLogic border)
        {
            int id = border.GetInstanceID();
            if (!border.readyToTakePapers) { handed.Remove(id); }
            if (!border.readyToTakeWallet) { walletSince.Remove(id); }
            if (!border.readyToTakePapers && !border.readyToTakeWallet) { return; }

            Camera camera = Camera.main;
            DragRigidbody drag = camera == null ? null : camera.GetComponent(typeof(DragRigidbody)) as DragRigidbody;
            if (drag == null) { return; }

            // Passport: only while no fine is pending (ActionRelay would test the wallet branch next).
            if (Passport && border.readyToTakePapers && !border.readyToTakeWallet && !handed.ContainsKey(id))
            {
                GameObject pass = GameObject.Find("PassportStuff");
                if (pass != null && (drag.isHolding1 == null || drag.isHolding1 == pass) && drag.isHolding2 != pass && drag.isHolding3 != pass)
                {
                    handed[id] = true;
                    drag.isHolding1 = pass;
                    Messages.Show(ModKeys.AutoPassport, "Border: passport handed over");
                    border.ActionRelay();
                }
                return;
            }

            if (Fines && border.readyToTakeWallet && !border.readyToTakePapers) { PayFine(border, drag, id); }
        }

        // Pays only when the wallet holds the whole fine, like FinePaid computes it. With too
        // little money nothing happens: FinePaid would run FinePaidInsufficiantFunds, which sets
        // readyToTakeWallet again, and the automation would repeat that every frame.
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void PayFine(BorderLogic border, DragRigidbody drag, int id)
        {
            float now = Time.time;
            if (!walletSince.ContainsKey(id)) { walletSince[id] = now; }
            if (!border.dialogueSpeechComplete && now - walletSince[id] < SpeechWait) { return; }

            var director = border.director == null ? null : border.director.GetComponent(typeof(Director)) as Director;
            GameObject walletObject = director == null ? null : director.wallet;
            var wallet = walletObject == null ? null : walletObject.GetComponent(typeof(Wallet)) as Wallet;
            GameObject car = border.carLogic != null ? border.carLogic : GameObject.FindWithTag("CarLogic");
            var logic = car == null ? null : car.GetComponent(typeof(CarLogic)) as CarLogic;
            if (wallet == null || logic == null || walletObject.name != "Wallet" || border.windowRelay == null) { return; }
            if (Vector3.Distance(car.transform.position, border.windowRelay.transform.position) > WindowRange) { return; }

            int fine = border.bannedGoodsFound + border.stolenGoodsFound > 0 ? (border.bannedGoodsFound + border.stolenGoodsFound) * 10 : logic.penaltyFare;
            if (fine <= 0 || fine > wallet.totalWealth) { return; }
            if (drag.isHolding1 != null && drag.isHolding1 != walletObject) { return; }

            bool wasHeld = drag.isHolding1 == walletObject;
            drag.isHolding1 = walletObject;
            Messages.Show(ModKeys.AutoPayFines, "Border: fine of " + fine + " paid");
            border.ActionRelay();
            // ActionRelay leaves the wallet in the hand (the player's own click does too).
            if (!wasHeld && drag.isHolding1 == walletObject) { drag.isHolding1 = null; }
        }

        // Start of BorderLogic.OpenGate: without a selected route the first one on the map is chosen,
        // then the original runs and opens the gate at once.
        public static void EnsureRoute(BorderLogic border)
        {
            if (!Route) { return; }
            try { ChooseRoute(border); }
            catch (Exception e) { Settings.Log("Border route: " + e.Message); }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void ChooseRoute(BorderLogic border)
        {
            var generator = border.director == null ? null : border.director.GetComponent(typeof(RouteGenerator)) as RouteGenerator;
            if (generator == null || generator.routeGenerated) { return; }
            // On the way home from the last country the map shows no routes.
            if (generator.routeLevel == 6 && generator.drivingTowardsHome) { return; }

            // The first route of the map (route 1, else the next one available); user, 2026-11-28.
            MapRelay chosen = null;
            foreach (GameObject text in new[] { generator.mapText1, generator.mapText2, generator.mapText3 })
            {
                MapRelay relay = text == null ? null : text.GetComponent(typeof(MapRelay)) as MapRelay;
                if (relay == null || relay.distance <= 0 || relay.mapIsLocked) { continue; }
                chosen = relay;
                break;
            }
            if (chosen == null) { return; }

            // MapRelay.Update starts SpawnRoute only while the map page is open; do its work here
            // (same calls and order as the game's coroutine, without the loading text) and mark
            // the relay so Update cannot do it a second time.
            chosen.LockMap();
            chosen.loadRouteGo = true;
            generator.routeChosenLength = chosen.distance;
            var cycle = generator.uDayCycle == null ? null : generator.uDayCycle.GetComponent(typeof(DNC_DayNight)) as DNC_DayNight;
            if (cycle != null) { cycle.isMorning = false; }
            GameObject uncle = GameObject.FindWithTag("Uncle");
            if (uncle != null) { (uncle.GetComponent(typeof(UncleLogic)) as UncleLogic).StartCoroutine("OpenHomeGate"); }
            switch (chosen.routeNumber)
            {
                case 1: generator.SpawnRoute1(); break;
                case 2: generator.SpawnRoute2(); break;
                case 3: generator.SpawnRoute3(); break;
            }
            Messages.Show(ModKeys.AutoRoute, "Border: route " + chosen.routeNumber + " chosen (" + chosen.distance + ")");
            ShowRouteInfo(generator, chosen);
        }

        // Route info (user, 2026-11-28): a white text for 6 seconds naming the route that was just
        // chosen. SpawnRouteN has set currentWeatherCondition and currentRoadCondition for it.
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void ShowRouteInfo(RouteGenerator generator, MapRelay chosen)
        {
            if (!Settings.On(ModKeys.RouteInfo)) { return; }
            int stopOff = 0;
            switch (chosen.routeNumber)
            {
                case 1: stopOff = generator.route1StopOff; break;
                case 2: stopOff = generator.route2StopOff; break;
                case 3: stopOff = generator.route3StopOff; break;
            }
            MessageOverlay.AddNote(InfoStrings.Route(chosen.routeNumber, chosen.distance, stopOff, generator.currentWeatherCondition, generator.currentRoadCondition), Time.realtimeSinceStartup);
        }
    }
}
