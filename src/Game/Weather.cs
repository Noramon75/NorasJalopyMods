namespace NorasJalopyMods
{
    // Weather (option): RouteGenerator.GetPrecipitation sets the thresholds sunChance, fogChance,
    // lightRainChance, heavyRainChance for the route level and then rolls the weather of the three
    // routes (GetRoute1 -> 2 -> 3, roll 0..100: sun if roll <= sun, fog up to fog, light rain up to
    // light, heavy rain up to heavy). SetWeather applies it at the start of a drive with the same
    // thresholds. The patch calls Roll instead of GetRoute1, so the thresholds can be set first.
    // Fog is a weather of its own in the game (it cannot be combined with sun or rain).
    public static class Weather
    {
        static string choice;

        public static void Roll(RouteGenerator rg)
        {
            if (choice == null) { choice = Settings.Value(ModKeys.Weather); }
            switch (choice)
            {
                case "sun": Set(rg, 100, 100, 100, 100, "always sun"); break;
                case "fog": Set(rg, -1, 100, 100, 100, "always fog"); break;
                case "lightrain": Set(rg, -1, -1, 100, 100, "always light rain"); break;
                case "heavyrain": Set(rg, -1, -1, -1, 100, "always heavy rain"); break;
                // The fog band becomes empty; its share goes to sun.
                case "nofog": Set(rg, rg.fogChance, rg.fogChance, rg.lightRainChance, rg.heavyRainChance, "no fog"); break;
            }
            rg.GetRoute1();
        }

        static void Set(RouteGenerator rg, int sun, int fog, int light, int heavy, string what)
        {
            rg.sunChance = sun;
            rg.fogChance = fog;
            rg.lightRainChance = light;
            rg.heavyRainChance = heavy;
            Messages.Show(ModKeys.Weather, "Weather: " + what + " for the next routes");
        }
    }
}
