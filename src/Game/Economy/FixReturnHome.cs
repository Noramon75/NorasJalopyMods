using System;
using System.Collections.Generic;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Fix: Returning home takes no time (key ReturnHomeFix). The pause menu's "Return home" calls
    // mainMenu.SaveAndReturnHome itself: it saves at home (SaveData(3), routeLevel 0) and reloads
    // the scene without counting a day, so the day counter and the economy that follows it stay
    // as they were (docs/game/economy.md). With the fix SaveAndReturnHome first adds the days
    // of FixReturnHomeRules: half a day per town from Berlin, rounded up, for the town the player
    // is in, else the destination of the road he is on. Each added day passes EcoMondayEconomy.NewDay
    // as a night does, so Economy changes on Mondays and Hard mode's rotation roll their change days
    // in between; the roll is saved with the days by SaveData(3) right afterwards.
    //
    // mainMenu.ReloadLevel1 (the travel book's restart) counts its own day and then calls
    // SaveAndReturnHome too; RestartDemo, which starts it, sets a flag so that call adds nothing.
    public static class FixReturnHome
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.ReturnHomeFix);
        static bool gameCountsDay;
        static RigidbodyController player;

        // Prefix of mainMenu.RestartDemo.
        public static void Restart(mainMenu menu)
        {
            // Hard+ refuses the restart in a prefix that runs after this one; no day is counted then.
            if (!BigHardModeRules.ReturnHomeAllowed(BigHardMode.HardLevel)) { return; }
            gameCountsDay = true;
        }

        // Prefix of mainMenu.SaveAndReturnHome.
        public static void Home(mainMenu menu)
        {
            bool counted = gameCountsDay;
            gameCountsDay = false;
            if (!on.On || counted || menu == null) { return; }
            try
            {
                RouteGenerator route = Scene.Route();
                Director director = route == null ? null : route.GetComponent(typeof(Director)) as Director;
                if (route == null || director == null) { Log(Level.Warn, "return home: no RouteGenerator or Director"); return; }
                int town = TownOfPlayer();
                int days = FixReturnHomeRules.Days(town, route.routeLevel, route.drivingTowardsHome);
                Log(Level.Debug, "return home: " + (town >= 0 ? "in town " + town : "on the road, route level " + route.routeLevel + (route.drivingTowardsHome ? " (home)" : " (out)"))
                    + ", " + days + " day(s) from day " + director.daysPassed);
                for (int i = 0; i < days; i++)
                {
                    director.daysPassed = EcoMondayEconomy.NewDay(director.daysPassed + 1);
                }
            }
            catch (Exception e) { Log(Level.Error, "return home: " + e.Message); }
        }

        // The code of the town (or Berlin's home) whose area holds the player, else InfoStrings.NoTown.
        // Searched afresh: the scene holds the towns it has spawned.
        internal static int TownOfPlayer()
        {
            if (Player.Controller(ref player) == null) { return InfoStrings.NoTown; }
            Vector3 at = player.transform.position;
            var roots = new List<GameObject>();
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(Hub_CitySpawn))) { roots.Add(((Component)o).gameObject); }
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(HomeLogic))) { roots.Add(((Component)o).gameObject); }
            foreach (GameObject go in roots)
            {
                int code;
                QolInfoTextRules.Area area = QolInfoText.TownArea(go, out code);
                if (area != null && area.Contains(at.x, at.z)) { return code; }
            }
            return InfoStrings.NoTown;
        }
    }
}
