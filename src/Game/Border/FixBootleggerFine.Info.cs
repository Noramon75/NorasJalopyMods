namespace NorasJalopyMods
{
    // Catalog entry of FixBootleggerFine, compiled into the app and the game (game side: Border/FixBootleggerFine.cs).
    internal static class FixBootleggerFineInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.BootleggerFineFix, Name = "Fix: Bootlegger achievement after a border fine", Tab = ModTab.Fix, Category = "Border", Group = FixGroup.World,
            Description = "The goods a guard has just taken from the car no longer count as smuggled through the border once you have paid the fine.",
            Achievements = "Helps: Bootlegger (smuggle 6 bottles of wine through a single checkpoint): without the fix it can unlock right after a fine for 6 bottles taken by the guard.",
            // Acts at the next border passed without a search.
            Applies = ModApplies.Now,
        };
    }
}
