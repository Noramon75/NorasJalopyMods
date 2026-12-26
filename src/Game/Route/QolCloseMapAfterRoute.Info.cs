namespace NorasJalopyMods
{
    // Catalog entry of QolCloseMapAfterRoute, compiled into the app and the game (game side: Route/QolCloseMapAfterRoute.cs).
    internal static class QolCloseMapAfterRouteInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.CloseMapAfterRoute, Name = "Map closes after route selection", Tab = ModTab.QualityOfLife, Category = "Route",
            Description = "Closes the travel book a moment after you choose a route in it.",
            Applies = ModApplies.NextScene,
        };
    }
}
