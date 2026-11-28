using System;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace NorasJalopyMods
{
    // Info text (user, 2026-11-28): "Region: <country>" and "Economy: <level>" at the top left in
    // the game scene, drawn by MessageOverlay; with the mod on the debug messages move below them.
    // The values come from the RouteGenerator on the Director (docs/information.md).
    public static class InfoText
    {
        const string GameScene = "Scn2_CheckpointBravo";
        // Seconds between two searches for the Director while it is missing.
        const float SearchInterval = 1f;
        static bool? enabled;
        static RouteGenerator generator;
        static float lastSearch = -SearchInterval;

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
            catch (Exception e) { Settings.Log("info text unavailable: " + e.Message); }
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

        // The lines to draw now, or null outside the game scene or while the values are unknown.
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static string[] Lines()
        {
            if (!Enabled || Application.loadedLevelName != GameScene) { return null; }
            if (generator == null)
            {
                float now = Time.realtimeSinceStartup;
                if (now - lastSearch < SearchInterval) { return null; }
                lastSearch = now;
                GameObject director = GameObject.FindWithTag("Director");
                generator = director == null ? null : director.GetComponent(typeof(RouteGenerator)) as RouteGenerator;
                if (generator == null) { return null; }
            }
            return new[]
            {
                InfoStrings.Region(generator.routeLevel, generator.drivingTowardsHome, BorderCrossed(generator)),
                InfoStrings.Economy(generator.economyState),
            };
        }
    }
}
