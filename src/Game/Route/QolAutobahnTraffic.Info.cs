namespace NorasJalopyMods
{
    // Catalog entry of QolAutobahnTraffic, compiled into the app and the game (game side: Route/QolAutobahnTraffic.cs).
    internal static class QolAutobahnTrafficInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.AutobahnTraffic, Name = "More traffic on the German Autobahn", Tab = ModTab.QualityOfLife, Category = "Route",
            Description = "On the roads through Germany the game's AI traffic density setting gives more cars per road piece: low 1-3, medium 2-6, high 3-9, max 4-12 (off stays off).",
            // Acts on the road pieces spawned afterwards.
            Applies = ModApplies.NextGeneration,
        };
    }
}
