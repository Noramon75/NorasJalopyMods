namespace NorasJalopyMods
{
    // Catalog entry of FixBorderFineSpeech, compiled into the app and the game (game side: Border/FixBorderFineSpeech.cs).
    internal static class FixBorderFineSpeechInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.BorderFineSpeechFix, Name = "Fix: Fine paid during the guard's speech", Tab = ModTab.Fix, Category = "Border", Group = FixGroup.World,
            Description = "The wallet is not taken while the guard is still speaking about a fine, stolen goods, or banned goods; the click does nothing and the wallet stays in your hand. The game takes it and then never opens the barrier.",
            Help = "When a guard fines you (damaged vehicles, stolen goods, banned goods), the game lets you hand over the wallet from the first line of his speech on, although he is still talking. If you do, the game takes the money, but the guard's speech is not over, so he never asks for the route or opens the barrier: the passport and the wallet are no longer accepted and the car stays locked.\n\nWith the fix a click with the wallet at the window is ignored while the guard speaks, and the wallet stays in your hand. Click through his lines first; the payment then works as usual. Automatic fine payment already waits for the end of the speech.",
            // Acts at every click on the window.
            Applies = ModApplies.Now,
        };
    }
}
