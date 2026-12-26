namespace NorasJalopyMods
{
    // Catalog entry of QolStuckTraffic, compiled into the app and the game (game side: Route/QolStuckTraffic.cs).
    internal static class QolStuckTrafficInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.StuckTraffic, Name = "AI cars removed when stuck", Tab = ModTab.QualityOfLife, Category = "Route",
            Description = "An AI car that has not moved for 30 seconds is removed.",
            // Checks the cars once a second from the switch on.
            Applies = ModApplies.Now,
        };
    }
}
