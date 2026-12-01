namespace NorasJalopyMods
{
    // Catalog entries of CheatWeather, compiled into the app and the game (game side: World/CheatWeather.cs).
    internal static class CheatWeatherInfo
    {
        // One switch per weather, on = it can occur (the game's default).
        // Named "Weather: <weather>" so the four sort together in the category World.
        internal static readonly ModInfo[] Infos =
        {
            Weather(ModKeys.WeatherNoSun, "Sun"),
            Weather(ModKeys.WeatherNoLightRain, "Light rain"),
            Weather(ModKeys.WeatherNoHeavyRain, "Heavy rain"),
            Weather(ModKeys.WeatherNoFog, "Fog"),
        };

        static ModInfo Weather(string key, string name) => new ModInfo
        {
            Key = key, Name = "Weather: " + name, Tab = ModTab.Cheats, Category = "World", Inverted = true, Description = "",
            KeepOne = "at least one weather has to stay possible.",
            // Applies to what is generated afterwards: the weather is rolled for each new route.
            Applies = ModApplies.NextGeneration,
        };
    }
}
