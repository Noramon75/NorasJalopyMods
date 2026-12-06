namespace NorasJalopyMods
{
    // Catalog entry of FixBorderWindow, compiled into the app and the game (game side: Border/FixBorderWindow.cs).
    internal static class FixBorderWindowInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.BorderWindowFix, Name = "Fix: Error at the border window with empty hands", Tab = ModTab.Fix, Category = "Border", Group = FixGroup.World,
            Description = "Clicking the guard's window with empty hands while he waits for the papers or the fine no longer causes an error.",
            // Acts at every click on the window.
            Applies = ModApplies.Now,
        };
    }
}
