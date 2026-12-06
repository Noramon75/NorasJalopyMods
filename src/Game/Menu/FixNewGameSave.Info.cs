namespace NorasJalopyMods
{
    // Catalog entry of FixNewGameSave, compiled into the app and the game (game side: Menu/FixNewGameSave.cs).
    internal static class FixNewGameSaveInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.NewGameSaveFix, Name = "Fix: Statistics and parts kept by a new game", Tab = ModTab.Fix, Category = "Menu", Group = FixGroup.Save,
            Description = "A new game starts with empty statistics, a cleaning counter of zero, no original-part flags, and a new licence plate; the game keeps those of the old game.",
            Achievements = "Helps: Proud Owner (wipe the car 50 times) and Purist (all original parts in Turkey): a new game no longer starts with the cleaning count and the original-part flags of the old one.",
            // Acts at the next new game.
            Applies = ModApplies.Now,
        };
    }
}
