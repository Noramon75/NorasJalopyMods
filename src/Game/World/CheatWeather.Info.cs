namespace NorasJalopyMods
{
    // Catalog entries of CheatWeather, compiled into the app and the game (game side: World/CheatWeather.cs).
    internal static class CheatWeatherInfo
    {
        // One switch per weather, on = it can occur (the game's default), in the order of the game's
        // weather code (0 sun, 1 fog, 2 light rain, 3 heavy rain). Named "Weather: <weather>" so the four
        // sort together in the category World; the app shows them under the heading "Weather" without
        // the prefix.
        internal static readonly ModInfo[] Infos =
        {
            Weather(ModKeys.WeatherNoSun, "Sun", 0),
            Weather(ModKeys.WeatherNoFog, "Fog", 1),
            Weather(ModKeys.WeatherNoLightRain, "Light rain", 2),
            Weather(ModKeys.WeatherNoHeavyRain, "Heavy rain", 3),
        };

        static ModInfo Weather(string key, string name, int code) => new ModInfo
        {
            Key = key, Name = "Weather: " + name, Tab = ModTab.Cheats, Category = "World", Inverted = true, Order = code,
            Description = "Makes " + name.ToLowerInvariant() + " possible when the game rolls a route.",
            KeepOne = "at least one weather has to stay possible.",
            // Applies to what is generated afterwards: the weather is rolled for each new route.
            Applies = ModApplies.NextGeneration,
        };
    }
}
