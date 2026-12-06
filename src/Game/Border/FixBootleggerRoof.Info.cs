namespace NorasJalopyMods
{
    // Catalog entry of FixBootleggerRoof, compiled into the app and the game (game side: Border/FixBootleggerRoof.cs).
    internal static class FixBootleggerRoofInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.BootleggerRoofFix, Name = "Fix: Roof rack baskets for the Bootlegger achievement", Tab = ModTab.Fix, Category = "Border", Group = FixGroup.World,
            Description = "Wine in baskets on the roof rack counts for the Bootlegger achievement, and wine in the boot's baskets counts once; the game counts the boot's baskets twice and never the roof's.",
            Achievements = "Helps: Bootlegger (smuggle 6 bottles of wine through a single checkpoint): wine in the roof rack's baskets counts.",
            // Acts at the next border passed without a search.
            Applies = ModApplies.Now,
        };
    }
}
