namespace NorasJalopyMods
{
    // Catalog entry of FixFreeMouse, compiled into the app and the game (game side: Controls/FixFreeMouse.cs).
    internal static class FixFreeMouseInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.FreeMouseFix, Name = "Fix: Mouse comes loose after switching windows", Tab = ModTab.Fix, Category = "Controls", Group = FixGroup.Remaining,
            Description = "After switching to another window and back, the mouse is held in the game again and turns your view.",
            // Acts at the next return to the game.
            Applies = ModApplies.Now,
        };
    }
}
