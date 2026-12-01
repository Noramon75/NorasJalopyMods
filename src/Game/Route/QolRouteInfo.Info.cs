namespace NorasJalopyMods
{
    // Catalog entry of QolRouteInfo, compiled into the app and the game (game side: Route/QolRouteInfo.cs).
    internal static class QolRouteInfoInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.RouteInfo, Name = "Route info", Tab = ModTab.QualityOfLife, Category = "Border & routes",
            Description = "Shows length, stop, weather, and road of the route that Automatic route selection chose.",
        };
    }
}
