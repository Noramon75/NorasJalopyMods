namespace NorasJalopyMods
{
    // Catalog entry of FixLowTraffic, compiled into the app and the game (game side: Route/FixLowTraffic.cs).
    internal static class FixLowTrafficInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.LowTrafficFix, Name = "Fix: No traffic at density Low", Tab = ModTab.Fix, Category = "Route", Group = FixGroup.World,
            Description = "Germany and Hungary have a few cars at the AI traffic density Low, not none at all.",
            // Acts on the road pieces spawned afterwards.
            Applies = ModApplies.NextGeneration,
        };
    }
}
