namespace NorasJalopyMods
{
    // Catalog entry of QolAutoRoute, compiled into the app and the game (game side: Route/QolAutoRoute.cs).
    internal static class QolAutoRouteInfo
    {
        // mods.ini values besides "game": routes chosen only on the way out, or both ways.
        internal const string Forwards = "forwards";
        internal const string Both = "both";

        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.AutoRoute, Name = "Route selected automatically", Tab = ModTab.QualityOfLife, Category = "Route", Warning = true,
            WarningText = "Approach gates slowly! If the motel is right next to the town gate (mainly in Malko Tarnovo), the route may be chosen before you want it.",
            Description = "Selects the first route at the border, the home gate, and the town gates when none is chosen.",
            Help = "only on the way out: on the way home you choose the route yourself.\nboth ways: the route is also selected on the way home.",
            Options =
            {
                new ModOption("game", "game", 0, SwitchTone.Off),
                new ModOption(Forwards, "only on the way out", 1, SwitchTone.Partial),
                new ModOption(Both, "both ways", 2, SwitchTone.On),
            },
        };
    }
}
