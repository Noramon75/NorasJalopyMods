namespace NorasJalopyMods
{
    // Catalog entry of FixBorderRoofSearch, compiled into the app and the game (game side: Border/FixBorderRoofSearch.cs).
    internal static class FixBorderRoofSearchInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.BorderRoofSearchFix, Name = "Fix: Roof rack baskets in the border search", Tab = ModTab.Fix, Category = "Border", Group = FixGroup.World,
            Description = "The border search looks into the baskets on the roof rack and counts the baskets in the boot once; the game searches the boot's baskets twice (twice the fine) and never the roof's.",
            // Acts at the next boot search.
            Applies = ModApplies.Now,
        };
    }
}
