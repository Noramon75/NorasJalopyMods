using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace NorasJalopyMods
{
    // World info (mods.ini key InfoText, the mod's former name): "Region", "Economy", and the route
    // lines of the current leg at the top left in the game scene, drawn by MessageOverlay; with the mod
    // on the debug messages move below them. The values come from the RouteGenerator on the Director
    // and from counting the leg's crates and wrecks once it is spawned (docs/information.md).
    public static class InfoText
    {
        const string GameScene = "Scn2_CheckpointBravo";
        // Seconds between two refreshes of the lines (and searches for the Director while it is missing).
        const float RefreshInterval = 1f;
        // The game spawns the whole leg at once: each segment's SpawnContinue.Start instantiates the
        // next one, so the chain is complete a few frames after the route spawns. The lines show the
        // route from the next refresh on, and the leg's objects are counted during CountWindow
        // seconds (the largest count wins), which covers slow frames during the spawn.
        const float CountWindow = 10f;
        static bool? enabled;
        static RouteGenerator generator;
        static float lastRefresh = -RefreshInterval;
        static string[] cached;

        public static bool Enabled
        {
            get
            {
                if (enabled == null) { enabled = Settings.On(ModKeys.InfoText); }
                return enabled.Value;
            }
        }

        // Start of RouteGenerator.Start (the game scene): makes sure the overlay exists, because
        // without a debug message nothing else would create it.
        public static void Attach()
        {
            if (!Enabled) { return; }
            try { MessageOverlay.Ensure(); }
            catch (Exception e) { Settings.Log("world info unavailable: " + e.Message); }
        }

        // The border of the current leg: BorderAuto.EnsureRoute (prefix on BorderLogic.OpenGate) calls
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
            catch (Exception e) { cached = null; Settings.Log("world info failed: " + e.Message); }
            return cached;
        }

        static string[] Build(float now)
        {
            if (generator == null)
            {
                // A new game scene has a new Director: forget the previous scene's leg.
                ResetLeg();
                GameObject director = GameObject.FindWithTag("Director");
                generator = director == null ? null : director.GetComponent(typeof(RouteGenerator)) as RouteGenerator;
                if (generator == null) { return null; }
            }
            UpdateLeg(now);
            bool chosen = spawnedAt >= 0f && now - spawnedAt >= RefreshInterval && generator.routeChosen >= 1 && generator.routeChosen <= 3;
            int? crates = null, locked = null, wrecks = null;
            if (chosen && baselineTaken) { crates = crateCount; locked = lockedCount; wrecks = wreckCount; }
            string[] route = InfoStrings.RouteLines(chosen, generator.routeChosenLength, StopOff(generator), generator.currentRoadCondition, crates, locked, wrecks);
            var lines = new List<string>(2 + route.Length);
            lines.Add(InfoStrings.Region(generator.routeLevel, generator.drivingTowardsHome, BorderCrossed(generator)));
            lines.Add(InfoStrings.Economy(generator.economyState));
            lines.AddRange(route);
            return lines.ToArray();
        }

        // routeNStopOff of the chosen route (0 petrol station, 1 scrapyard), as Route info reads it.
        static int StopOff(RouteGenerator g)
        {
            switch (g.routeChosen)
            {
                case 1: return g.route1StopOff;
                case 2: return g.route2StopOff;
                case 3: return g.route3StopOff;
                default: return 0;
            }
        }

        // The leg: while no route is chosen (RouteGenerator.routeGenerated false, from the night's
        // sleep or the scene start until a route is chosen) the IDs of all crates, locked crates,
        // wrecks, and road segments are the baseline. The leg counts as spawned at the first refresh
        // with routeGenerated set and a road segment (SpawnContinue) outside the baseline; the map's
        // LockMap sets routeGenerated before the spawn, so the flag alone is not enough. Everything
        // outside the baseline then belongs to the leg (SpawnContinue.SpawnCrates, SpawnAbandonCar).
        // Read only: nothing of the world generation is changed.
        static readonly List<int> baseline = new List<int>();
        static bool baselineTaken;
        static float spawnedAt = -1f;
        static int crateCount, lockedCount, wreckCount;

        static void ResetLeg()
        {
            baseline.Clear();
            baselineTaken = false;
            spawnedAt = -1f;
            crateCount = lockedCount = wreckCount = 0;
        }

        static void UpdateLeg(float now)
        {
            if (!generator.routeGenerated)
            {
                spawnedAt = -1f;
                crateCount = lockedCount = wreckCount = 0;
                baseline.Clear();
                AddIds(typeof(BoxLogic));
                AddIds(typeof(padLock));
                AddIds(typeof(abandonCar));
                AddIds(typeof(SpawnContinue));
                baseline.Sort();
                baselineTaken = true;
                return;
            }
            if (spawnedAt < 0f)
            {
                if (CountNew(typeof(SpawnContinue)) == 0) { return; }
                spawnedAt = now;
            }
            if (now - spawnedAt <= CountWindow)
            {
                crateCount = Math.Max(crateCount, CountNew(typeof(BoxLogic)));
                lockedCount = Math.Max(lockedCount, CountNew(typeof(padLock)));
                wreckCount = Math.Max(wreckCount, CountNew(typeof(abandonCar)));
            }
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
    }
}
