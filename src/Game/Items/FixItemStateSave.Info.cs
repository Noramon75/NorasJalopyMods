namespace NorasJalopyMods
{
    // Catalog entry of FixItemStateSave, compiled into the app and the game (game side: Items/FixItemStateSave.cs).
    internal static class FixItemStateSaveInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.ItemStateSaveFix, Name = "Fix: Item states in the save", Tab = ModTab.Fix, Category = "Items", Group = FixGroup.Save,
            Description = "Items in the boot, on the roof rack, and in the home storage load with the condition, fill level, and charge of the last save, not of the first save of the session.",
            // Acts at every save.
            Applies = ModApplies.Now,
        };
    }
}
