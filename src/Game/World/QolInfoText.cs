using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // World info (mods.ini key InfoText, the mod's former name): "Region", "Economy", and the route
    // lines of the current leg at the top left in the game scene, drawn by MessageOverlay; with the mod
    // on the debug messages move below them. The values come from the RouteGenerator on the Director
    // and from counting the leg's crates and wrecks once it is spawned (docs/game/world.md).
    public static class QolInfoText
    {
        const string GameScene = "Scn2_CheckpointBravo";
        // Seconds between two refreshes of the lines (and searches for the Director while it is missing).
        const float RefreshInterval = 1f;
        // The game spawns the whole leg at once: each segment's SpawnContinue.Start instantiates the
        // next one, so the chain is complete a few frames after the route spawns. The lines show the
        // route from the next refresh on, and the leg's objects are counted during CountWindow
        // seconds (the largest count wins), which covers slow frames during the spawn.
        const float CountWindow = 10f;
        static readonly ModSwitch enabled = new ModSwitch(ModKeys.InfoText);
        static RouteGenerator generator;
        static float lastRefresh = -RefreshInterval;
        static string[] cached;

        public static bool Enabled
        {
            get
            {
                return enabled.On;
            }
        }

        // Start of RouteGenerator.Start (the game scene): makes sure the overlay exists, because
        // without a debug message nothing else would create it.
        public static void Attach()
        {
            if (!Enabled) { return; }
            try { MessageOverlay.Ensure(); }
            catch (Exception e) { Log(Level.Error, "world info unavailable: " + e.Message); }
        }

        // The border of the current leg: BorderOpenGate.EnsureRoute (prefix on BorderLogic.OpenGate) calls
        // Crossed when a gate opens with a route chosen; a new route level or direction resets it.
        static int crossedLevel = -1;
        static bool crossedHome;

        public static void Crossed(RouteGenerator generator)
        {
            if ((object)generator == null || !generator.routeGenerated) { return; }
            crossedLevel = generator.routeLevel;
            crossedHome = generator.drivingTowardsHome;
        }

        static bool BorderCrossed(RouteGenerator generator)
        {
            return crossedLevel == generator.routeLevel && crossedHome == generator.drivingTowardsHome;
        }

        // The lines to draw now, or null outside the game scene or while the Director is missing.
        // Called from OnGUI (several times per frame); rebuilt once per RefreshInterval.
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static string[] Lines()
        {
            if (!Enabled || Application.loadedLevelName != GameScene) { return null; }
            float now = Time.realtimeSinceStartup;
            if (now - lastRefresh < RefreshInterval) { return cached; }
            lastRefresh = now;
            try { cached = Build(now); }
            catch (Exception e) { cached = null; Log(Level.Error, "world info failed: " + e.Message); }
            return cached;
        }

        static string[] Build(float now)
        {
            if (generator == null)
            {
                // A new game scene has a new Director: forget the previous scene's leg and towns.
                ResetLeg();
                towns.Clear();
                homeSearched = false;
                generator = Scene.Route();
                if (generator == null) { return null; }
            }
            UpdateLeg(now);
            bool chosen = spawnedAt >= 0f && now - spawnedAt >= RefreshInterval && generator.routeChosen >= 1 && generator.routeChosen <= 3;
            int? crates = null, locked = null, wrecks = null;
            if (chosen && baselineTaken) { crates = crateCount; locked = lockedCount; wrecks = wreckCount; }
            string[] route = InfoStrings.RouteLines(chosen, generator.routeChosenLength, StopOff(generator), generator.currentRoadCondition, crates, locked, wrecks, true);
            var lines = new List<string>(2 + route.Length);
            lines.Add(InfoStrings.Region(generator.routeLevel, generator.drivingTowardsHome, BorderCrossed(generator), TownOfPlayer()));
            lines.Add(InfoStrings.Economy(generator.economyState));
            lines.AddRange(route);
            // Hard mode hides the stop-off lines (Hard) or all but Region and Route (Hard+); the
            // overlay draws as many lines as it gets.
            return BigHardMode.On ? BigHardModeRules.InfoLines(BigHardMode.HardLevel, lines.ToArray()) : lines.ToArray();
        }

        // The kind of the leg's stop-off: once the leg is spawned, the stop-off the game built
        // (spawnedKind); before that the chosen route's (StopOffs), as Route info shows it.
        static int StopOff(RouteGenerator g)
        {
            if (spawnedKind >= 0) { return spawnedKind; }
            return ChosenKind(g);
        }

        static int ChosenKind(RouteGenerator g)
        {
            switch (g.routeChosen)
            {
                case 1: return StopOffs.Kind(g, g.route1StopOff);
                case 2: return StopOffs.Kind(g, g.route2StopOff);
                case 3: return StopOffs.Kind(g, g.route3StopOff);
                default: return InfoStrings.UnknownStop;
            }
        }

        // The leg: while no route is chosen (RouteGenerator.routeGenerated false, from the night's
        // sleep or the scene start until a route is chosen) the IDs of all crates, locked crates,
        // wrecks, and road segments are the baseline. The leg counts as spawned at the first refresh
        // with routeGenerated set and a road segment (SpawnContinue) outside the baseline; the map's
        // LockMap sets routeGenerated before the spawn, so the flag alone is not enough. Everything
        // outside the baseline then belongs to the leg (SpawnContinue.SpawnCrates, SpawnAbandonCar).
        // Read only: nothing of the world generation is changed.
        //
        // Searching the scene for these types costs about 100 ms with all four (game 1.0, a town
        // scene of about 7000 objects), so it is pushed, not polled: the baseline is taken when a
        // route is locked (BeforeLock, a prefix on MapRelay.LockMap, which every way of choosing a
        // route runs: the travel book, Route selected automatically, the debug console), and the leg is
        // counted at a few moments after its spawn (CountAt), not at every refresh. Region and
        // economy are only fields of the RouteGenerator and are read at every refresh.
        static readonly float[] CountAt = { 1f, 3f, CountWindow };
        // How long after a lock the leg's first road segment is looked for (once per refresh).
        const float SpawnSearch = 30f;
        static float lockedAt = -1f;
        static int countsDone;
        static readonly List<int> baseline = new List<int>();
        static bool baselineTaken;
        static float spawnedAt = -1f;
        static int crateCount, lockedCount, wreckCount;
        // The stop-off found among the leg's spawned objects (InfoStrings kind), -1 until found.
        static int spawnedKind = -1;

        static void ResetLeg()
        {
            baseline.Clear();
            baselineTaken = false;
            spawnedAt = -1f;
            crateCount = lockedCount = wreckCount = 0;
            spawnedKind = -1;
            lockedAt = -1f;
            countsDone = 0;
        }

        static void TakeBaseline()
        {
            baseline.Clear();
            AddIds(typeof(BoxLogic));
            AddIds(typeof(padLock));
            AddIds(typeof(abandonCar));
            AddIds(typeof(SpawnContinue));
            if (generator != null && generator.spawnedRouteSegments != null)
            {
                foreach (GameObject go in generator.spawnedRouteSegments) { if (go != null) { baseline.Add(go.GetInstanceID()); } }
            }
            baseline.Sort();
            baselineTaken = true;
        }

        // Prefix of MapRelay.LockMap: a route is about to be chosen, so the scene as it is now is the
        // baseline; the leg spawns after it.
        public static void BeforeLock(MapRelay relay)
        {
            if (!Enabled) { return; }
            try
            {
                if (generator == null) { generator = Scene.Route(); }
                if (generator == null || generator.routeGenerated) { return; }
                TakeBaseline();
                lockedAt = Time.realtimeSinceStartup;
                spawnedAt = -1f;
                countsDone = 0;
                crateCount = lockedCount = wreckCount = 0;
                // A route chosen right after another one (the debug console's route create closes
                // one and locks the next in the same frame) must not keep the previous stop-off.
                spawnedKind = -1;
            }
            catch (Exception e) { Log(Level.Error, "world info: " + e.Message); }
        }

        static void UpdateLeg(float now)
        {
            if (!generator.routeGenerated)
            {
                // A new leg starts with the next lock; nothing is searched until then.
                baselineTaken = false;
                lockedAt = -1f;
                spawnedAt = -1f;
                countsDone = 0;
                crateCount = lockedCount = wreckCount = 0;
                spawnedKind = -1;
                return;
            }
            if (!baselineTaken) { return; }
            if (spawnedAt < 0f)
            {
                if (lockedAt < 0f || now - lockedAt > SpawnSearch) { return; }
                if (CountNew(typeof(SpawnContinue)) == 0) { return; }
                spawnedAt = now;
            }
            if (countsDone < CountAt.Length && now - spawnedAt >= CountAt[countsDone])
            {
                countsDone++;
                crateCount = Math.Max(crateCount, CountNew(typeof(BoxLogic)));
                lockedCount = Math.Max(lockedCount, CountNew(typeof(padLock)));
                wreckCount = Math.Max(wreckCount, CountNew(typeof(abandonCar)));
                if (spawnedKind < 0) { FindStopOff(); }
                // The leg's destination town (or home) is spawned with the leg.
                NoteAll(typeof(Hub_CitySpawn));
                NoteAll(typeof(HomeLogic));
            }
        }

        // SpawnContinue.SpawnStopOff adds the stop-off it instantiates to
        // RouteGenerator.spawnedRouteSegments: the first of those with a ScrapYard is a scrapyard,
        // one with RefuelLogic or PetrolStationDistanceCheck a petrol station (objects in the
        // baseline and towns are left out; towns have petrol stations of their own). A kind other
        // than the chosen route's
        // (StopOffs) is logged.
        static void FindStopOff()
        {
            if (generator.spawnedRouteSegments == null) { return; }
            foreach (GameObject go in generator.spawnedRouteSegments)
            {
                // Only what the leg added (the list keeps earlier legs' objects).
                if (go == null || baseline.BinarySearch(go.GetInstanceID()) >= 0) { continue; }
                if (Has(go, typeof(Hub_CitySpawn)) || Has(go, typeof(HomeLogic))) { continue; }
                int kind = Has(go, typeof(ScrapYard)) ? InfoStrings.Scrapyard
                    : Has(go, typeof(RefuelLogic)) || Has(go, typeof(PetrolStationDistanceCheck)) ? InfoStrings.PetrolStation : -1;
                if (kind < 0) { continue; }
                spawnedKind = kind;
                int chosen = ChosenKind(generator);
                Log(chosen == kind ? Level.Debug : Level.Warn, "world info: the leg's stop-off is " + go.name + (chosen == kind ? "" : ", not the kind of the chosen route's stop-off index (route " + generator.routeChosen + ")"));
                return;
            }
        }

        static bool Has(GameObject go, Type type)
        {
            return go.GetComponentsInChildren(type, true).Length > 0;
        }

        static void AddIds(Type type)
        {
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(type)) { baseline.Add(o.GetInstanceID()); }
        }

        static int CountNew(Type type)
        {
            int n = 0;
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(type))
            {
                if (baseline.BinarySearch(o.GetInstanceID()) < 0) { n++; }
            }
            return n;
        }
            // The towns the player can be in, each with its ground area, worked out once per town: the
        // town of the night (RouteGenerator.startingEnvironment after a sleep, spawnedHub after a
        // load in a town), home (searched once per scene), and the leg's destination (searched at
        // the leg's count moments). A town the game destroys drops out. Read only, like the rest.
        sealed class Town
        {
            public GameObject Root;
            public int Code;
            public QolInfoTextRules.Area Area;
            // Where the root stood when the area was measured.
            public Vector3 At;
        }

        static readonly List<Town> towns = new List<Town>();
        static bool homeSearched;
        static RigidbodyController player;

        // The code of the town the player is in (InfoStrings.Town), or InfoStrings.NoTown.
        static int TownOfPlayer()
        {
            Note(generator.startingEnvironment);
            Note(generator.spawnedHub);
            if (!homeSearched)
            {
                homeSearched = true;
                NoteAll(typeof(HomeLogic));
            }
            towns.RemoveAll(t => t.Root == null);
            foreach (Town t in towns) { Follow(t); }
            if (Player.Controller(ref player) == null) { return InfoStrings.NoTown; }
            Vector3 at = player.transform.position;
            foreach (Town t in towns)
            {
                if (t.Area.Contains(at.x, at.z)) { return t.Code; }
            }
            return InfoStrings.NoTown;
        }

        static void NoteAll(Type type)
        {
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(type))
            {
                var c = o as Component;
                if (c != null) { Note(c.gameObject); }
            }
        }

        // A night in a town's motel puts the town, reached by car far away, at the world's origin
        // (BedLogic): its area is measured again there.
        static void Follow(Town town)
        {
            Vector3 now = town.Root.transform.position;
            if ((now - town.At).sqrMagnitude < 1f) { return; }
            int code;
            QolInfoTextRules.Area area = TownArea(town.Root, out code);
            if (area == null) { return; }
            town.Area = area;
            town.At = now;
            Log(Level.Debug, "world info: town " + InfoStrings.Town(code) + " was moved, now at " + area);
        }

        // A town's area: around its origin, streets (Hub_CitySpawn.roadTargets), gate, and motel;
        // home's around the origin of the home's part of Berlin, the bed, the car's and the uncle's
        // start, the storage, the gate, and the start of the road (HomeLogic.continueTarget). The
        // way home ends at that origin, about 300 units from the home's courtyard.
        static void Note(GameObject go)
        {
            if (go == null) { return; }
            GameObject root = go.transform.root.gameObject;
            foreach (Town known in towns) { if (known.Root == root) { return; } }
            int code;
            QolInfoTextRules.Area area = TownArea(root, out code);
            if (area == null) { return; }
            towns.Add(new Town { Root = root, Code = code, Area = area, At = root.transform.position });
            Log(Level.Debug, "world info: town " + InfoStrings.Town(code) + " at " + area);
        }

        // The ground area of the town or home that go belongs to (the rule above Note), with its
        // code (InfoStrings.Town: 0 home, 1 Dresden .. 6 Istanbul); null for anything else. Time
        // trial takes the start and end of its legs from it.
        // homeOnly: Berlin's area without the origin of home's part and its continue target (the
        // end of the road from Dresden), so it covers only the house, the garage, and the gate
        // (Time trial's line there lies just before the garage, not at the road's end).
        internal static QolInfoTextRules.Area TownArea(GameObject go, out int code, bool homeOnly = false)
        {
            code = InfoStrings.NoTown;
            if (go == null) { return null; }
            GameObject root = go.transform.root.gameObject;
            var points = new List<float[]>();
            var hub = root.GetComponentInChildren(typeof(Hub_CitySpawn)) as Hub_CitySpawn;
            var home = hub == null ? root.GetComponentInChildren(typeof(HomeLogic)) as HomeLogic : null;
            if (!(homeOnly && home != null)) { Add(points, root.transform); }
            if (hub != null)
            {
                code = hub.countryHUBCode;
                if (hub.roadTargets != null) { foreach (Transform r in hub.roadTargets) { Add(points, r); } }
                Add(points, hub.gateObj);
                Add(points, hub.spawnedMotel);
            }
            else if (home != null)
            {
                code = 0;
                Add(points, home.bed);
                Add(points, home.carStartLoc);
                Add(points, home.uncleStartLoc);
                Add(points, home.homeStorageLoc);
                Add(points, home.gateObj);
                if (!homeOnly) { Add(points, home.continueTarget); }
            }
            else { return null; }
            return QolInfoTextRules.Around(points, QolInfoTextRules.TownMargin);
        }

        static void Add(List<float[]> points, GameObject go) { if (go != null) { Add(points, go.transform); } }

        static void Add(List<float[]> points, Transform t)
        {
            if (t != null) { points.Add(new[] { t.position.x, t.position.z }); }
        }
    }
}
