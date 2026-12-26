namespace NorasJalopyMods
{
    // Catalog entry of FixBorderFineSpeech, compiled into the app and the game (game side: Border/FixBorderFineSpeech.cs).
    internal static class FixBorderFineSpeechInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.BorderFineSpeechFix, Name = "Fix: Fine paid during the guard's speech", Tab = ModTab.Fix, Category = "Border", Group = FixGroup.World,
            Description = "The guard takes the wallet only after his speech about a fine. Paid earlier, he never opens the barrier.",
            Help = "Click through the guard's lines first, then hand over the wallet. Border fines paid automatically waits by itself.",
            // Acts at every click on the window.
            Applies = ModApplies.Now,
        };
    }
}
