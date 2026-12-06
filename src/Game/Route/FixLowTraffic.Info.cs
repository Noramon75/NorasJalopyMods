namespace NorasJalopyMods
{
    // Catalog entry of FixLowTraffic, compiled into the app and the game (game side: Route/FixLowTraffic.cs).
    internal static class FixLowTrafficInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.LowTrafficFix, Name = "Fix: No traffic at density Low", Tab = ModTab.Fix, Category = "Route", Group = FixGroup.World,
            Description = "At the AI traffic density Low the game spawns no cars at all in Germany and Hungary; with the fix a road piece there gets none or one, as Low is meant.",
            // Acts on the road pieces spawned afterwards.
            Applies = ModApplies.NextGeneration,
        };
    }
}
