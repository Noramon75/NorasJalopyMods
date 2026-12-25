namespace NorasJalopyMods
{
    // Catalog entry of FixOddDigits, compiled into the app and the game (game side: Items/FixOddDigits.cs).
    internal static class FixOddDigitsInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.OddDigitsFix, Name = "Fix: Odd digits on notepad and till", Tab = ModTab.Fix, Category = "Items", Group = FixGroup.Economy,
            Description = "Prices and part values are shown without stray digits: \"0.05\" instead of \"0.050\", \"0.002\" instead of \"0.001999999\".",
            // Acts whenever a number is written.
            Applies = ModApplies.Now,
        };
    }
}
