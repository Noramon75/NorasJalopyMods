namespace NorasJalopyMods
{
    // Catalog entry of QolAutobahnTraffic, compiled into the app and the game (game side: Route/QolAutobahnTraffic.cs).
    internal static class QolAutobahnTrafficInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.AutobahnTraffic, Name = "Autobahn traffic increased", Tab = ModTab.QualityOfLife, Category = "Route", Warning = true,
            WarningText = "Can lower the frame rate massively, above all at a high traffic density.",
            Description = "Increases the car density on the German Autobahn.",
            Help = "AI cars per road piece, by the game's AI traffic density:\n\noff: none\nlow: 1 to 3\nmedium: 2 to 6\nhigh: 3 to 9\nmax: 4 to 12",
            // Acts on the road pieces spawned afterwards.
            Applies = ModApplies.NextGeneration,
        };
    }
}
