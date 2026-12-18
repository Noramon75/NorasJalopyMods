namespace NorasJalopyMods
{
    // Catalog entry of FixMenuClicks, compiled into the app and the game (game side: Menu/FixMenuClicks.cs).
    internal static class FixMenuClicksInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.MenuClickFix, Name = "Fix: Menu entries react only in the middle", Tab = ModTab.Fix, Category = "Menu", Group = FixGroup.Save,
            Description = "The entries of the pause and options menus react to a click on their whole text in every language. The game sizes the click areas for one language, so a longer entry reacts only on a part of its text.",
            // Checked a few times a second while the game scene runs.
            Applies = ModApplies.Now,
        };
    }
}
