namespace NorasJalopyMods
{
    // Catalog entry of FixBerlinWall, compiled into the app and the game (game side: Route/FixBerlinWall.cs).
    internal static class FixBerlinWallInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.BerlinWallFix, Name = "Fix: Invisible wall before Berlin", Tab = ModTab.Fix, Category = "Route", Group = FixGroup.World,
            Description = "The median at the last roundabout before Berlin on the way home starts where its rail can be seen; the game lets it start about 20 units earlier, invisible, right at the roundabout's exit, where it stops the car or forces it onto the oncoming side.",
            // Acts on the roundabout spawned on the way home, within half a second.
            Applies = ModApplies.Now,
        };
    }
}
