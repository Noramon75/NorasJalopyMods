namespace NorasJalopyMods
{
    // Catalog entry of FixWalletDelay, compiled into the app and the game (game side: Economy/FixWalletDelay.cs).
    internal static class FixWalletDelayInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.WalletDelayFix, Name = "Fix: Money after quick purchases", Tab = ModTab.Fix, Category = "Economy", Group = FixGroup.Economy,
            Description = "A payment is taken at once, so two quick purchases can no longer take the wallet below zero.",
            // Acts at the next payment.
            Applies = ModApplies.Now,
        };
    }
}
