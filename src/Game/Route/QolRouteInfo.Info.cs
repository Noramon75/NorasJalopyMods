namespace NorasJalopyMods
{
    // Catalog entry of QolRouteInfo, compiled into the app and the game (game side: Route/QolRouteInfo.cs).
    internal static class QolRouteInfoInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.RouteInfo, Name = "Route info", Tab = ModTab.QualityOfLife, Category = "Route",
            Description = "Shows length, stop, weather, and road of the route that Route selected automatically chose.",
        };
    }
}
