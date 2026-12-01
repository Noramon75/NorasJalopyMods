namespace NorasJalopyMods
{
    // Catalog entry of QolAutoRoute, compiled into the app and the game (game side: Route/QolAutoRoute.cs).
    internal static class QolAutoRouteInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.AutoRoute, Name = "Automatic route selection", Tab = ModTab.QualityOfLife, Category = "Border & routes", Warning = true,
            WarningText = "Drive up to a gate slowly: it only starts to open about 12 m before it, and a car that hits it can block it. Near the town gate the route is also chosen before you pick one yourself or turn around, which can get in the way when the motel is close to it.",
            Description = "Selects the first route at the border, the home gate, and the town gates when none is chosen.",
        };
    }
}
