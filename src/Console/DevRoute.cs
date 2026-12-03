using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace NorasJalopyMods
{
    // "route create <d> <s> <sf> <w> <r>": a route of the console's choosing, built by the game's own
    // route code as route 1 of the map and chosen at once.
    //
    // The game makes the map's three routes in one chain (RouteGenerator.RouteDistances ->
    // GetRoadCondition -> GetPrecipitation -> GetRoute1 -> 2 -> 3): a length of 3 to 6 segments each
    // (Random.Range(3, 7)), a roll against the road thresholds (goodRoadConditionChance,
    // poorRoadConditionChance) and the weather thresholds (sunChance .. heavyRainChance, see
    // WeatherBands), a stop-off (only on routes longer than 3: route1StopOffPoint 1..length-1, the
    // kind route1StopOff indexing the stop-off objects, see StopOffs), and the segments
    // (Gather<country>Route1, which fills route1Segments up to index 5, so 6 segments at most).
    // Here the chain runs once as in the game; then length, road and weather thresholds are set so
    // that GetRoute1 can only roll the wanted values, GetRoute1 runs again, and the stop-off is set
    // and route 1's segments gathered again. SpawnRoute1 (through QolAutoRoute.ChooseRoute) then
    // applies weather and road (SetWeather, SetRoadConditions) with the same thresholds.
    //
    // A route already chosen is closed first: its segments are destroyed (RouteGenerator.DeleteRoute
    // without the town, which the game's version destroys too when it runs after a night in a motel)
    // and the map is unlocked as BedLogic.WakeUpFromLoad does.
    internal static class DevRoute
    {
        internal const string Usage = "route create <d> <s> <sf> <w> <r>";

        static readonly string[] Weathers = { "sun", "light rain", "heavy rain", "fog" };
        // The console's weather numbers (0 sun, 1 light rain, 2 heavy rain, 3 fog) as WeatherBands bands.
        static readonly int[] WeatherBand = { CheatWeatherRules.Sun, CheatWeatherRules.LightRain, CheatWeatherRules.HeavyRain, CheatWeatherRules.Fog };
        // The console's road numbers (0 good, 1 bad, 2 poor) as the game's road codes (InfoStrings.Road:
        // 0 good, 1 poor, 2 bad).
        static readonly int[] RoadCode = { 0, 2, 1 };

        internal static string Create(string[] a)
        {
            if (a.Length != 7) { return DevHelp.Usage("route create"); }
            int[] v = new int[5];
            for (int i = 0; i < 5; i++)
            {
                if (!int.TryParse(a[i + 2], NumberStyles.Integer, CultureInfo.InvariantCulture, out v[i])) { return "not a number: " + a[i + 2] + "; " + DevHelp.Usage("route create"); }
            }
            int direction = v[0], length = v[1], stop = v[2], weather = v[3], road = v[4];
            if (direction < 0 || direction > 1) { return "direction 0 (onwards) or 1 (back)"; }
            if (length < 3 || length > 6) { return "segments 3 to 6 (the game builds no longer routes)"; }
            if (stop < 0 || stop > 2) { return "stop 0 (none), 1 (scrapyard) or 2 (fuel station)"; }
            if (weather < 0 || weather > 3) { return "weather 0 (sun), 1 (light rain), 2 (heavy rain) or 3 (fog)"; }
            if (road < 0 || road > 2) { return "road 0 (good), 1 (bad) or 2 (poor)"; }

            RouteGenerator g = Scene.Route();
            if (g == null) { return "no route generator"; }
            bool home = direction == 1;
            if (!home && g.routeLevel >= 6) { return "Istanbul has no way onwards"; }
            if (home && g.routeLevel <= 0) { return "Berlin has no way back"; }
            string where = InTown(g);
            if (where != null) { return where; }

            string closed = g.routeGenerated ? Close(g) + "; " : "";
            g.drivingTowardsHome = home;
            if (!home) { g.borderOpen = true; }

            // The game's chain for a fresh map, then route 1 again with only the wanted values possible.
            g.RouteDistances();
            g.route1Distance = length;
            bool[] allowed = new bool[4];
            allowed[WeatherBand[weather]] = true;
            int[] t = CheatWeatherRules.Thresholds(new[] { g.sunChance, g.fogChance, g.lightRainChance, g.heavyRainChance }, allowed);
            g.sunChance = t[CheatWeatherRules.Sun];
            g.fogChance = t[CheatWeatherRules.Fog];
            g.lightRainChance = t[CheatWeatherRules.LightRain];
            g.heavyRainChance = t[CheatWeatherRules.HeavyRain];
            // Road: code 0 up to the good threshold, 1 up to the poor one, 2 above.
            int code = RoadCode[road];
            g.goodRoadConditionChance = code == 0 ? 100 : -1;
            g.poorRoadConditionChance = code == 2 ? -1 : 100;
            g.GetRoute1();

            string stopText;
            if (stop == 0)
            {
                g.route1StopOffPoint = 0;
                g.route1StopOff = 0;
                stopText = "no stop";
            }
            else
            {
                int want = stop == 1 ? InfoStrings.Scrapyard : InfoStrings.PetrolStation;
                int index = -1;
                for (int i = 0; i < 4 && index < 0; i++) { if (StopOffs.Kind(g, i) == want) { index = i; } }
                if (index < 0) { return closed + "no " + InfoStrings.StopOff(4, want) + " on this leg"; }
                g.route1StopOff = index;
                g.route1StopOffPoint = UnityEngine.Random.Range(1, length);
                stopText = InfoStrings.StopOff(4, want) + " in segment " + (g.route1StopOffPoint + 1);
            }
            GatherRoute1(g);
            g.SetRoute1Text();

            if (!QolAutoRoute.ChooseRoute(g, "dev", 1)) { return closed + "route 1 could not be chosen"; }
            return closed + "route " + (home ? "back" : "onwards") + " from level " + g.routeLevel + ": " + length + " segments, " + stopText
                + ", " + Weathers[weather] + " (game: " + InfoStrings.Weather(g.currentWeatherCondition) + ")"
                + ", " + InfoStrings.Road(code) + " (game: " + InfoStrings.Road(g.currentRoadCondition) + ")";
        }

        // Null while the player is in the town (inside the horizontal bounds of the town's renderers),
        // else why not.
        static string InTown(RouteGenerator g)
        {
            GameObject town = g.spawnedHub != null ? g.spawnedHub : g.startingEnvironment;
            if (town == null) { return "no town"; }
            RigidbodyController player = null;
            Player.Controller(ref player);
            if (player == null) { return "no player"; }
            bool any = false;
            Bounds b = new Bounds(town.transform.position, Vector3.zero);
            foreach (Renderer r in town.GetComponentsInChildren<Renderer>())
            {
                if (!any) { b = r.bounds; any = true; } else { b.Encapsulate(r.bounds); }
            }
            Vector3 p = player.transform.position;
            if (any && p.x >= b.min.x && p.x <= b.max.x && p.z >= b.min.z && p.z <= b.max.z) { return null; }
            return "routes are made only in the town (" + town.name + "); the player is outside it";
        }

        // Destroys the chosen route's segments and its destination town, but not the town the player
        // is in, and unlocks the map. The route's last segment spawned the destination at once and
        // set RouteGenerator.firstSegmentTarget to its exit (SpawnContinue), where the next route
        // would start; it is set back to this town's exit (Hub_CitySpawn or, in Berlin,
        // HomeLogic.continueTarget).
        static string Close(RouteGenerator g)
        {
            int destroyed = 0;
            GameObject town = g.spawnedHub != null ? g.spawnedHub : g.startingEnvironment;
            var keep = new List<GameObject> { g.spawnedHub, g.startingEnvironment };
            foreach (GameObject segment in g.spawnedRouteSegments)
            {
                if (segment == null || keep.Contains(segment)) { continue; }
                UnityEngine.Object.Destroy(segment);
                destroyed++;
            }
            g.spawnedRouteSegments.Clear();
            int towns = 0;
            foreach (Hub_CitySpawn hub in UnityEngine.Object.FindObjectsOfType(typeof(Hub_CitySpawn)))
            {
                if (town != null && hub.transform.root.gameObject == town.transform.root.gameObject) { continue; }
                UnityEngine.Object.Destroy(hub.transform.root.gameObject);
                towns++;
            }
            foreach (HomeLogic homeLogic in UnityEngine.Object.FindObjectsOfType(typeof(HomeLogic)))
            {
                if (town != null && homeLogic.transform.root.gameObject == town.transform.root.gameObject) { continue; }
                UnityEngine.Object.Destroy(homeLogic.transform.root.gameObject);
                towns++;
            }
            GameObject start = TownExit(town);
            if (start != null) { g.firstSegmentTarget = start; }
            g.routeGenerated = false;
            g.routeAmmo = 0;
            foreach (GameObject text in new[] { g.mapText1, g.mapText2, g.mapText3 })
            {
                MapRelay relay = text == null ? null : text.GetComponent(typeof(MapRelay)) as MapRelay;
                if (relay == null) { continue; }
                relay.mapIsLocked = false;
                relay.highlighted = false;
                relay.selectedRoute = false;
                relay.loadRouteGo = false;
                relay.cutOffValue = 1f;
                TextMesh mesh = relay.GetComponent(typeof(TextMesh)) as TextMesh;
                if (mesh != null) { mesh.color = Color.black; }
                if (relay.redCross != null) { relay.redCross.renderer.material.SetFloat("_Cutoff", 1f); }
                if (relay.redCirc != null) { relay.redCirc.renderer.material.SetFloat("_Cutoff", 1f); }
            }
            return "closed route " + g.routeChosen + " (" + destroyed + " segments, " + towns + " towns" + (start == null ? ", start point not found" : "") + ")";
        }

        static GameObject TownExit(GameObject town)
        {
            if (town == null) { return null; }
            Hub_CitySpawn hub = town.GetComponentInChildren(typeof(Hub_CitySpawn)) as Hub_CitySpawn;
            if (hub != null) { return hub.continueTarget; }
            HomeLogic homeLogic = town.GetComponentInChildren(typeof(HomeLogic)) as HomeLogic;
            return homeLogic != null ? homeLogic.continueTarget : null;
        }

        // As GetRoute1 picks the segment gatherer: by direction and route level.
        static void GatherRoute1(RouteGenerator g)
        {
            int k = g.drivingTowardsHome ? g.routeLevel - 1 : g.routeLevel;
            switch (Math.Max(0, k))
            {
                case 0: g.GatherGermanRoute1(); break;
                case 1: g.GatherCSFRRoute1(); break;
                case 2: g.GatherHUNRoute1(); break;
                case 3: g.GatherYUGORoute1(); break;
                case 4: g.GatherBULRoute1(); break;
                default: g.GatherTURKRoute1(); break;
            }
        }
    }
}
