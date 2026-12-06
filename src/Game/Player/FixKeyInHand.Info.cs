namespace NorasJalopyMods
{
    // Catalog entry of FixKeyInHand, compiled into the app and the game (game side: Player/FixKeyInHand.cs).
    internal static class FixKeyInHandInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.KeyInHandFix, Name = "Fix: Car key kept when getting into the car", Tab = ModTab.Fix, Category = "Player", Group = FixGroup.Economy,
            Description = "The car key stays in the hand when you sit down or go to bed, also when it is in the second or third hand; the game throws it away from there.",
            // Acts at every sitting down and every night.
            Applies = ModApplies.Now,
        };
    }
}
