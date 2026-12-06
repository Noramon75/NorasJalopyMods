namespace NorasJalopyMods
{
    // Catalog entry of FixRouteWeather, compiled into the app and the game (game side: Route/FixRouteWeather.cs).
    internal static class FixRouteWeatherInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.RouteWeatherFix, Name = "Fix: Heavy rain on route 2 and in Turkey", Tab = ModTab.Fix, Category = "Route", Group = FixGroup.World,
            Description = "Heavy rain on the second route is real weather and not only the map icon, and the last legs in Turkey no longer leave one roll in twenty without weather; the game's heavy rain there goes to another route.",
            // Acts at the next route roll.
            Applies = ModApplies.Now,
        };
    }
}
