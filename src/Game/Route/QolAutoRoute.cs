using System;
using System.Runtime.CompilerServices;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Route selected automatically: the first route is chosen at the border (hook BorderOpenGate), the
    // home gate, and the town gates; with "forwards" only on the way out. docs/game/route.md.
    public static class QolAutoRoute
    {
        // Distance from the car to the home gate or the town gate within which the route is chosen
        // (about 10 m from the fence). Game units (about 2.5 per metre, from the player's height):
        // 30 is roughly 12 m (10 and 25 were too few, 60 too many).
        const float GateRange = 30f;
        // Seconds the town gate takes to open with the mod (the game's tween takes 8).
        const float GateOpenSeconds = 2.5f;
        // Seconds between two checks of the gates.
        const float GateInterval = 0.25f;

        static float nextGateCheck;

        static readonly ModSwitch route = new ModSwitch(ModKeys.AutoRoute);

        // Any setting but the game's: "forwards" (only on the way out) or "both".
        internal static bool Route
        {
            get
            {
                string v = route.Value;
                return v == QolAutoRouteInfo.Forwards || v == QolAutoRouteInfo.Both;
            }
        }

        // "forwards": routes are chosen only on the way out (away from Berlin); on the way back the
        // player chooses.
        internal static bool ForwardsOnly
        {
            get { return route.Value == QolAutoRouteInfo.Forwards; }
        }

        // Whether the mod chooses a route for the generator's current direction.
        internal static bool RouteFor(RouteGenerator generator)
        {
            if (!Route) { return false; }
            return !ForwardsOnly || generator == null || !generator.drivingTowardsHome;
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
            catch (Exception e) { Log(Level.Error, "Gate route: " + e.Message); }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void CheckGates(CarLogic car)
        {
            float now = Time.time;
            var generator = Scene.Route();
            // A chosen route ends the checks until the next night; its reasons are written anew then.
            if (generator == null || generator.routeGenerated) { lastGateReason = null; return; }
            if (generator.routeLevel == 6 && generator.drivingTowardsHome) { return; }
            if (!RouteFor(generator)) { GateLog(now, "only forwards, and the direction is home"); return; }
            // The player drives the car (also stops while the game is paused) and does not read the map.
            if (!QolExtraButtons.InDriverSeat()) { GateLog(now, "not in the driver's seat"); return; }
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
            var logic = Scene.Uncle();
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
                // The town's gate is the way home, which "forwards" leaves to the player.
                if (ForwardsOnly) { GateLog(now, "only forwards, town gate is the way home"); return; }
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
                if (menu != null) { HelperPickUpKeys.CloseMap(map, menu); Log(Level.Info, "Gate: travel book closed"); }
            }
            // A turn without a chosen route would leave the direction on "head back" for the
            // player's own choice in the map book, which then spawns a route home although the map
            // was read as the way on. So the direction goes back to "on" when no route could be chosen.
            if (turned && !chosen) { TurnOnward(generator, bookOpen); noTurnUntil = now + 10f; }
            // SpawnRouteN opens the town's gate for a route home, but with the route chosen here the
            // fence can stay shut in front of the moving car, so the gate is opened here as well
            // (GateOpen again, harmless when the game already started it, then a faster tween).
            if (townGate <= GateRange && townGate <= home && generator.routeGenerated && generator.drivingTowardsHome && hub != null && hub.gateObj != null)
            {
                hub.GateOpen();
                // The same target as GateOpen (x 37.5 on the last level, else 15), but faster, so the
                // gate is open before the car arrives; the newer tween replaces the game's.
                iTween.MoveTo(hub.gateObj, iTween.Hash("x", generator.routeLevel == 6 ? 37.5f : 15f, "time", GateOpenSeconds, "islocal", true, "easetype", "easeoutsine"));
                Log(Level.Info, "Gate: town gate opened");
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
            Log(Level.Info, "Gate: direction set to head back");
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
            Log(Level.Info, "Gate route: no route could be chosen after turning home; direction set back to on");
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

        static string lastGateReason;

        // Diagnostics (the fence in Tarnovo): why no route was chosen, at level Trace, at most every
        // 2 seconds.
        // Why the gate check did nothing, written when the reason changes: the check runs 4 times
        // per second from the night's sleep until a route is chosen, also while the player walks
        // about, so repeating a reason would fill the log and the screen. Digits are left out of
        // the comparison (the distances in "no gate within" change while driving).
        static void GateLog(float now, string reason)
        {
            if (!ModLog.On(Level.Trace)) { return; }
            string key = StripDigits(reason);
            if (key == lastGateReason) { return; }
            lastGateReason = key;
            Log(Level.Trace, "Gate route: " + reason);
        }

        static string StripDigits(string text)
        {
            var sb = new System.Text.StringBuilder(text.Length);
            foreach (char c in text) { if (!char.IsDigit(c)) { sb.Append(c); } }
            return sb.ToString();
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
        // True when a route was chosen here. number: the route of the map to take (1 to 3), or 0 for
        // the first one available.
        internal static bool ChooseRoute(RouteGenerator generator, string label, int number = 0)
        {
            if (generator == null || generator.routeGenerated) { return false; }
            // On the last level (Istanbul) the way on has no routes; the way home has (MapLogic.ChangeMap1
            // switches the three route texts on there).
            if (generator.routeLevel == 6 && !generator.drivingTowardsHome) { return false; }

            // The first route of the map (route 1, else the next one available), or the one asked for.
            MapRelay chosen = null;
            foreach (GameObject text in new[] { generator.mapText1, generator.mapText2, generator.mapText3 })
            {
                MapRelay relay = text == null ? null : text.GetComponent(typeof(MapRelay)) as MapRelay;
                if (relay == null || relay.distance <= 0 || relay.mapIsLocked) { continue; }
                if (number > 0 && relay.routeNumber != number) { continue; }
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
            var uncleLogic = Scene.Uncle();
            if (uncleLogic != null) { uncleLogic.StartCoroutine("OpenHomeGate"); }

            switch (chosen.routeNumber)
            {
                case 1: generator.SpawnRoute1(); break;
                case 2: generator.SpawnRoute2(); break;
                case 3: generator.SpawnRoute3(); break;
            }
            Log(Level.Info, label + ": route " + chosen.routeNumber + " chosen (" + chosen.distance + ")");
            QolRouteInfo.ShowRouteInfo(generator, chosen);
            return true;
        }
    }
}
