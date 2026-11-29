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
        // Distance from the car to the home gate or the town gate within which the route is chosen
        // (about 10 m from the fence). Game units (about 2.5 per metre, from the player's height):
        // 30 is roughly 12 m (10 and 25 were too few, 60 too many).
        const float GateRange = 30f;
        // Seconds the town gate takes to open with the mod (the game's tween takes 8).
        const float GateOpenSeconds = 2.5f;
        // Seconds between two checks of the gates.
        const float GateInterval = 0.25f;

        static float nextGateCheck;

        static bool? passport;
        static bool? fines;
        static bool? route;
        static bool? driveOn;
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

        static bool DriveOn
        {
            get
            {
                if (driveOn == null) { driveOn = Settings.On(ModKeys.BorderDriveOn); }
                return driveOn.Value;
            }
        }

        // Start of BorderLogic.Update (every frame, every border).
        public static void Tick(BorderLogic border)
        {
            if (DriveOn)
            {
                try { WatchRelease(border); }
                catch (Exception e) { releasedBorder = null; Settings.Log("Drive on after border control: " + e.Message); }
            }
            if (!Passport && !Fines) { return; }
            try { Step(border); }
            catch (Exception e) { Settings.Log("Border automation: " + e.Message); }
        }

        // Drive on after border control. The border hands the car back only in OpenGate's main
        // branch (with a route chosen): it clears Director.isSatAtBorder, lifts the border state
        // (BorderControlStateOff: driver's door, preventIgnition), starts the gate's 5 s tween, and
        // sets borderCrossed, which nothing else sets or clears. So a border whose borderCrossed
        // turns true has just let the car pass, whoever opened the gate (NoSearch's tween, the
        // route check in Update, Automatic route selection). The car arrived in BorderControlState,
        // which ran DrivingStop (handbrake applied); the engine keeps running, since preventIgnition
        // blocks the key until the release.
        const float DriveOnWindow = 3f;
        static readonly Dictionary<int, bool> crossed = new Dictionary<int, bool>();
        static BorderLogic releasedBorder;
        static float releasedUntil;
        static string lastBlocked;

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void WatchRelease(BorderLogic border)
        {
            int id = border.GetInstanceID();
            bool now = border.borderCrossed;
            bool before;
            bool known = crossed.TryGetValue(id, out before);
            crossed[id] = now;
            if (known && now && !before)
            {
                releasedBorder = border;
                releasedUntil = Time.time + DriveOnWindow;
                lastBlocked = null;
                DriveOnShow("Release", "border released the car");
            }
            if ((object)releasedBorder != (object)border) { return; }

            GameObject carObject = border.carLogic != null ? border.carLogic : GameObject.FindWithTag("CarLogic");
            var car = carObject == null ? null : carObject.GetComponent(typeof(CarLogic)) as CarLogic;
            WheelLogic wheel = SteeringWheel.Of(car);
            string blocked = SteeringWheel.Blocked(wheel, car);
            if (blocked == null)
            {
                if (ExtraButtons.GamePaused()) { return; }
                releasedBorder = null;
                DriveOnShow("Drive", "driving mode entered");
                SteeringWheel.Click(wheel);
                return;
            }
            // Seat and engine are the player's choice: nothing is done for them. The other reasons
            // (the handbrake lever still moving and the like) may clear within a few seconds.
            bool final = blocked == "already driving" || blocked == "not in the driver's seat" || blocked == "engine off" || blocked == "no steering wheel";
            if (final || Time.time > releasedUntil)
            {
                releasedBorder = null;
                DriveOnShow("NoDrive", "driving mode not entered (" + blocked + ")");
                return;
            }
            if (Messages.Enabled && blocked != lastBlocked) { lastBlocked = blocked; Settings.Log("Drive on after border control: waiting (" + blocked + ")"); }
        }

        static void DriveOnShow(string key, string text)
        {
            Messages.Show(ModKeys.BorderDriveOn + "." + key, "Drive on after border control: " + text);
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
            if (!Route && !InfoText.Enabled) { return; }
            try
            {
                var generator = border.director == null ? null : border.director.GetComponent(typeof(RouteGenerator)) as RouteGenerator;
                if (Route) { ChooseRoute(generator, "Border"); }
                // The gate opens only with a route chosen (OpenGate asks for one otherwise): the
                // player crosses this border now (World info's Region).
                if (InfoText.Enabled) { InfoText.Crossed(generator); }
            }
            catch (Exception e) { Settings.Log("Border route: " + e.Message); }
        }

        // Start of CarLogic.Update (every frame, one car): the way on also needs a route where the
        // uncle opens the home gate or the town gate: within about 10 m of the fence (also at home) a route is
        // chosen as well. Checked 4 times per second. RouteGenerator.routeGenerated is false only from
        // the night's sleep (BedLogic: DeleteRoute) until a route is chosen, so the choice cannot
        // repeat, and it does not fire when arriving at a gate with a route already chosen.
        public static void Approach(CarLogic car)
        {
            if (!Route) { return; }
            float now = Time.time;
            if (now < nextGateCheck) { return; }
            nextGateCheck = now + GateInterval;
            try { CheckGates(car); }
            catch (Exception e) { Settings.Log("Gate route: " + e.Message); }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void CheckGates(CarLogic car)
        {
            float now = Time.time;
            GameObject director = GameObject.FindWithTag("Director");
            var generator = director == null ? null : director.GetComponent(typeof(RouteGenerator)) as RouteGenerator;
            if (generator == null || generator.routeGenerated) { return; }
            if (generator.routeLevel == 6 && generator.drivingTowardsHome) { return; }
            // The player drives the car (also stops while the game is paused) and does not read the map.
            if (!ExtraButtons.InDriverSeat()) { GateLog(now, "not in the driver's seat"); return; }
            // Only while driving up to the gate: at home the parked car can stand within the range,
            // and getting in should not choose a route yet.
            // CarControleScript sits on the car's root, two levels above CarLogic (CarPerformance:
            // carLogic.transform.parent.parent); on CarLogic itself it is missing (always
            // "car not moving").
            var control = car.transform.root.GetComponent(typeof(CarControleScript)) as CarControleScript;
            if (control == null) { GateLog(now, "no CarControleScript on the car"); return; }
            if (control.currentSpeed < MinApproachSpeed) { GateLog(now, "car not moving"); return; }
            var map = generator.mapObject == null ? null : generator.mapObject.GetComponent(typeof(MapLogic)) as MapLogic;
            var book = map == null || map.animatedBook == null ? null : map.animatedBook.GetComponent(typeof(Animator)) as Animator;
            // An open book is closed after an automatic choice (below), never opened.
            bool bookOpen = book != null && book.GetBool("isBookOpen");

            // Home gate (the uncle's gateObj, the one OpenHomeGate moves) and the gate of the town
            // the night was spent in (Hub_CitySpawn.gateObj, opened by SpawnRouteN on the way back;
            // the game takes spawnedHub, else startingEnvironment).
            Vector3 carPosition = car.transform.position;
            GameObject uncle = GameObject.FindWithTag("Uncle");
            var logic = uncle == null ? null : uncle.GetComponent(typeof(UncleLogic)) as UncleLogic;
            GameObject town = generator.spawnedHub != null ? generator.spawnedHub : generator.startingEnvironment;
            var hub = town == null ? null : town.GetComponent(typeof(Hub_CitySpawn)) as Hub_CitySpawn;
            // The uncle's gate is the home gate (BedLogic sets it to HomeLogic.gateObj only when
            // sleeping at home); a motel town's courtyard fence is the town's gate.
            GameObject homeGate = logic == null ? null : logic.gateObj;
            float home = Distance(carPosition, homeGate);
            float townGate = Distance(carPosition, hub == null ? null : hub.gateObj);
            float nearest = Mathf.Min(home, townGate);
            if (nearest > GateRange)
            {
                GateLog(now, "no gate within " + GateRange + " m (uncle " + (logic == null ? "missing" : "found") + ", home gate " + (homeGate == null ? "-" : PathOf(homeGate.transform)) + " at " + Round(home) + " m, town gate at " + Round(townGate) + " m)");
                return;
            }
            // The town's gate (Hub_CitySpawn.gateObj) is the exit towards home: the game opens it only
            // for a route home (SpawnRouteN -> GateOpen), the way on starts at the border. Every
            // morning BedLogic sets the direction to "onward", and the player turns it in the map
            // book ("head back", MapRelay route 8). Driving up to the town's gate therefore turns the
            // direction home first, as that button does (route chosen,
            // fence stayed shut; with the book the gate always opened).
            bool turned = false;
            if (townGate <= GateRange && townGate <= home && !generator.drivingTowardsHome)
            {
                if (generator.routeLevel == 0) { GateLog(now, "town gate at home level"); return; }
                // After a turn that found no route, not again for a while: each turn and turn-back
                // runs the map's page code (ChangeMap1/2) 4 times per second otherwise.
                if (now < noTurnUntil) { GateLog(now, "no route after the last turn home, waiting"); return; }
                turned = TurnHome(generator, bookOpen);
            }
            bool chosen = ChooseRoute(generator, "Gate");
            if (chosen && bookOpen && map != null)
            {
                mainMenu menu = UnityEngine.Object.FindObjectOfType(typeof(mainMenu)) as mainMenu;
                if (menu != null) { PickUpKeys.CloseMap(map, menu); Messages.Show(ModKeys.AutoRoute + ".Book", "Gate: travel book closed"); }
            }
            // A turn without a chosen route would leave the direction on "head back" for the
            // player's own choice in the map book, which then spawns a route home although the map
            // was read as the way on (route 2 chosen, route 2 home
            // spawned). So the direction goes back to "on" when no route could be chosen.
            if (turned && !chosen) { TurnOnward(generator, bookOpen); noTurnUntil = now + 10f; }
            // SpawnRouteN opens the town's gate for a route home; in game the route
            // home was chosen and the fence stayed shut, so the gate is opened here as well (the
            // same tween to the same place, harmless when the game already started it).
            if (townGate <= GateRange && townGate <= home && generator.routeGenerated && generator.drivingTowardsHome && hub != null && hub.gateObj != null)
            {
                hub.GateOpen();
                // The same target as GateOpen (x 37.5 on the last level, else 15), but faster, so the
                // gate is open before the car arrives; the newer tween replaces the game's.
                iTween.MoveTo(hub.gateObj, iTween.Hash("x", generator.routeLevel == 6 ? 37.5f : 15f, "time", GateOpenSeconds, "islocal", true, "easetype", "easeoutsine"));
                Messages.Show(ModKeys.AutoRoute + ".TownGate", "Gate: town gate opened");
            }
        }

        // What the map book's direction button does when it turns to "head back". True when it
        // turned.
        [MethodImpl(MethodImplOptions.NoInlining)]
        static bool TurnHome(RouteGenerator generator, bool bookOpen)
        {
            var director = generator.GetComponent(typeof(Director)) as Director;
            if (director != null && director.isSatAtBorder) { return false; }
            generator.drivingTowardsHome = true;
            var map = generator.mapObject == null ? null : generator.mapObject.GetComponent(typeof(MapLogic)) as MapLogic;
            if (map != null)
            {
                var text = map.changeDirectionText == null ? null : map.changeDirectionText.GetComponent(typeof(TextMesh)) as TextMesh;
                if (text != null) { text.text = Language.Get("ui_headback_02", "Inspector_UI"); }
                map.ChangeMap1();
                if (!bookOpen) { HidePages(map); }
            }
            Messages.Show(ModKeys.AutoRoute + ".Home", "Gate: direction set to head back");
            return true;
        }

        // The button's other way: back to "on" (the button then reads "Head back" again).
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void TurnOnward(RouteGenerator generator, bool bookOpen)
        {
            generator.drivingTowardsHome = false;
            var map = generator.mapObject == null ? null : generator.mapObject.GetComponent(typeof(MapLogic)) as MapLogic;
            if (map != null)
            {
                var text = map.changeDirectionText == null ? null : map.changeDirectionText.GetComponent(typeof(TextMesh)) as TextMesh;
                if (text != null) { text.text = Language.Get("ui_headback_01", "Inspector_UI"); }
                map.ChangeMap2();
                if (!bookOpen) { HidePages(map); }
            }
            Settings.Log("Gate route: no route could be chosen after turning home; direction set back to on");
        }

        // ChangeMap1/2 are the direction button's page code: they switch the route texts and a
        // destination marker on (ChangeMap1 on the last level shows the three route texts), which
        // the game only does with the book open. With the book closed those texts floated where the
        // pages would be; the closing branch of MapLogic.Update switches them off, so do the same.
        static void HidePages(MapLogic map)
        {
            for (int i = 0; i < map.routeText1.Length; i++)
            {
                var relay = map.routeText1[i] == null ? null : map.routeText1[i].GetComponent(typeof(MapRelay)) as MapRelay;
                if (relay != null && relay.spawnedRoute != null) { relay.spawnedRoute.SetActive(false); }
                if (map.routeText1[i] != null) { map.routeText1[i].SetActive(false); }
            }
            for (int i = 0; i < map.destinations.Length; i++)
            {
                if (map.destinations[i] != null) { map.destinations[i].SetActive(false); }
            }
        }

        static float noTurnUntil;

        // km/h on the speedometer.
        const float MinApproachSpeed = 2f;

        static float nextGateLog;

        // Diagnostics (the fence in Tarnovo): why no route was chosen, into
        // the log only, with debug messages on, at most every 2 seconds.
        static void GateLog(float now, string reason)
        {
            if (!Messages.Enabled || now < nextGateLog) { return; }
            nextGateLog = now + 2f;
            Settings.Log("Gate route: " + reason);
        }
        static float Distance(Vector3 position, GameObject gate)
        {
            return gate == null ? float.MaxValue : Vector3.Distance(position, gate.transform.position);
        }

        static string Round(float metres) { return metres == float.MaxValue ? "-" : Mathf.RoundToInt(metres).ToString(); }

        static string PathOf(Transform t)
        {
            string path = t.name;
            for (Transform p = t.parent; p != null; p = p.parent) { path = p.name + "/" + path; }
            return path;
        }

        // label: where the choice was made, for the debug message ("Border", "Gate").
        [MethodImpl(MethodImplOptions.NoInlining)]
        // True when a route was chosen here.
        static bool ChooseRoute(RouteGenerator generator, string label)
        {
            if (generator == null || generator.routeGenerated) { return false; }
            // On the last level (Istanbul) the way on has no routes; the way home has (MapLogic.ChangeMap1
            // switches the three route texts on there).
            if (generator.routeLevel == 6 && !generator.drivingTowardsHome) { return false; }

            // The first route of the map (route 1, else the next one available).
            MapRelay chosen = null;
            foreach (GameObject text in new[] { generator.mapText1, generator.mapText2, generator.mapText3 })
            {
                MapRelay relay = text == null ? null : text.GetComponent(typeof(MapRelay)) as MapRelay;
                if (relay == null || relay.distance <= 0 || relay.mapIsLocked) { continue; }
                chosen = relay;
                break;
            }
            if (chosen == null) { return false; }

            // MapRelay.Update starts SpawnRoute only while the map page is open; do its work here
            // (same calls and order as the game's coroutine, without the loading text) and mark
            // the relay so Update cannot do it a second time.
            chosen.LockMap();
            chosen.loadRouteGo = true;
            generator.routeChosenLength = chosen.distance;
            var cycle = generator.uDayCycle == null ? null : generator.uDayCycle.GetComponent(typeof(DNC_DayNight)) as DNC_DayNight;
            if (cycle != null) { cycle.isMorning = false; }
            GameObject uncle = GameObject.FindWithTag("Uncle");
            var uncleLogic = uncle == null ? null : uncle.GetComponent(typeof(UncleLogic)) as UncleLogic;
            if (uncleLogic != null) { uncleLogic.StartCoroutine("OpenHomeGate"); }

            switch (chosen.routeNumber)
            {
                case 1: generator.SpawnRoute1(); break;
                case 2: generator.SpawnRoute2(); break;
                case 3: generator.SpawnRoute3(); break;
            }
            Messages.Show(ModKeys.AutoRoute, label + ": route " + chosen.routeNumber + " chosen (" + chosen.distance + ")");
            ShowRouteInfo(generator, chosen);
            return true;
        }

        // Route info: a white text for 6 seconds naming the route that was just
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
