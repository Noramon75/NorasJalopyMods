namespace NorasJalopyMods
{
    // How many AI cars a road piece gets (docs/game/route.md#ai-traffic). The game's
    // SpawnContinue.SpawnAICars reads the title menu's AI traffic density (ES2 "aiCount", 0 off to
    // 4, missing: treated like the menu's default 2 here) and rolls a count per piece by route
    // level and direction; Random.Range(int, int) leaves out its upper bound. Engine-free so the
    // app-side tests can check it.
    internal static class AICarSpawnRules
    {
        public const int MissingSetting = 2;

        // The legs through Germany: outbound route level 0 (Berlin to Dresden), homebound level 1.
        public static bool Germany(int routeLevel, bool home) => home ? routeLevel == 1 : routeLevel == 0;

        // The legs whose "low" density rolls Random.Range(0, 1), always 0 cars: Germany,
        // Czechoslovakia, and Hungary (outbound levels 0 to 2, homebound 1 to 3). Turkey (outbound 5,
        // homebound 6) rolls one car there; Yugoslavia and Bulgaria spawn none at any density.
        public static bool LowIsEmpty(int routeLevel, bool home) => home ? routeLevel >= 1 && routeLevel <= 3 : routeLevel >= 0 && routeLevel <= 2;

        // More traffic on the Autobahn: density d gives d to 3 * d cars per piece (0, 1-3, 2-6,
        // 3-9, 4-12); as Random.Range(min, max + 1).
        public static void AutobahnRange(int setting, out int min, out int max)
        {
            if (setting < 0 || setting > 4) { setting = MissingSetting; }
            min = setting;
            max = 3 * setting;
        }

        // The density that applies: the menu's maximum while the level holds the traffic there
        // (Hard+, whatever the save holds), else the saved one (-1: none saved).
        public static int Density(int saved, bool held) => held ? BigHardModeRules.TrafficDensity : saved;

        // The game's own count of SpawnContinue.SpawnAICars as a range min..max (both included):
        // only the legs with a branch get cars (outbound levels 0, 1, 2, 5; homebound 1, 2, 3, 6).
        // Density 0: none; 1: none (Turkey 1); 2: 0 to 2 (Turkey 2 to 3); 3: 2 to 3 (Turkey 3);
        // 4: 4; none saved (-1): 2 to 3; any other value: none.
        public static void GameCount(int density, int routeLevel, bool home, out int min, out int max)
        {
            min = max = 0;
            bool leg = home ? routeLevel == 1 || routeLevel == 2 || routeLevel == 3 || routeLevel == 6
                : routeLevel == 0 || routeLevel == 1 || routeLevel == 2 || routeLevel == 5;
            if (!leg) { return; }
            bool turkey = home ? routeLevel == 6 : routeLevel == 5;
            switch (density)
            {
                case -1: min = 2; max = 3; break;
                case 1: if (turkey) { min = max = 1; } break;
                case 2: min = turkey ? 2 : 0; max = turkey ? 3 : 2; break;
                case 3: min = turkey ? 3 : 2; max = 3; break;
                case 4: min = max = 4; break;
            }
        }
    }
}
