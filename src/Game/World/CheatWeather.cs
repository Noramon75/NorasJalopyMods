using System.Collections.Generic;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Weather: which weathers can occur. RouteGenerator.GetPrecipitation sets the thresholds
    // sunChance, fogChance, lightRainChance, heavyRainChance for the route level and then rolls the
    // weather of the three routes (GetRoute1 -> 2 -> 3). SetWeather applies it at the start of a
    // drive with the same thresholds. The patch calls Roll instead of GetRoute1, so the thresholds
    // can be changed first (WeatherBands). Fog is a weather of its own in the game.
    public static class CheatWeather
    {
        // mods.ini keys in the order of WeatherBands (sun, fog, light rain, heavy rain); "1" =
        // the weather is left out.
        static readonly string[] ExcludeKeys = { ModKeys.WeatherNoSun, ModKeys.WeatherNoFog, ModKeys.WeatherNoLightRain, ModKeys.WeatherNoHeavyRain };
        static readonly ModSwitch[] exclude = { new ModSwitch(ExcludeKeys[0]), new ModSwitch(ExcludeKeys[1]), new ModSwitch(ExcludeKeys[2]), new ModSwitch(ExcludeKeys[3]) };

        public static void Roll(RouteGenerator rg)
        {
            bool[] allowed = new bool[4];
            for (int i = 0; i < 4; i++) { allowed[i] = !exclude[i].On; }
            int[] t = CheatWeatherRules.Thresholds(new[] { rg.sunChance, rg.fogChance, rg.lightRainChance, rg.heavyRainChance }, allowed);
            if (t != null)
            {
                rg.sunChance = t[CheatWeatherRules.Sun];
                rg.fogChance = t[CheatWeatherRules.Fog];
                rg.lightRainChance = t[CheatWeatherRules.LightRain];
                rg.heavyRainChance = t[CheatWeatherRules.HeavyRain];
                var names = new List<string>();
                for (int i = 0; i < 4; i++) { if (allowed[i]) { names.Add(CheatWeatherRules.Names[i]); } }
                Log(Level.Info, "Weather: only " + string.Join(", ", names.ToArray()) + " for the next routes");
            }
            rg.GetRoute1();
        }
    }
}
