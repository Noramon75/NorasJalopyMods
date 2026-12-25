namespace NorasJalopyMods
{
    // Catalog entry of FixFordFence, compiled into the app and the game (game side: Route/FixFordFence.cs).
    internal static class FixFordFenceInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.FordFenceFix, Name = "Fix: Stuck in the fence at the ford", Tab = ModTab.Fix, Category = "Route", Group = FixGroup.World,
            Description = "The fence along the track to the ford in the CSFR stops you and the car instead of holding you fast.",
            // Acts on the next road piece the game builds.
            Applies = ModApplies.Now,
        };
    }
}
