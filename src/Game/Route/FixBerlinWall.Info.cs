namespace NorasJalopyMods
{
    // Catalog entry of FixBerlinWall, compiled into the app and the game (game side: Route/FixBerlinWall.cs).
    internal static class FixBerlinWallInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.BerlinWallFix, Name = "Fix: Invisible wall before Berlin", Tab = ModTab.Fix, Category = "Route", Group = FixGroup.World,
            Description = "The invisible wall at the exit of the last roundabout before Berlin is gone.",
            // Acts on the roundabout spawned on the way home, within half a second.
            Applies = ModApplies.Now,
        };
    }
}
