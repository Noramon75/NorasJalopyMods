namespace NorasJalopyMods
{
    // Catalog entry of FixTutorialOil, compiled into the app and the game (game side: Menu/FixTutorialOil.cs).
    internal static class FixTutorialOilInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.TutorialOilFix, Name = "Fix: Oil mix when skipping the tutorial", Tab = ModTab.Fix, Category = "Menu", Group = FixGroup.Save,
            Description = "A new game started with Skip Tutorial gets the optimal oil mix in the tank instead of the rich one.",
            // Acts when Skip Tutorial is clicked on the title screen.
            Applies = ModApplies.Now,
        };
    }
}
