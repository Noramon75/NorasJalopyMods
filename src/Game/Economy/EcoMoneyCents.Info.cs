namespace NorasJalopyMods
{
    // Catalog entry of EcoMoneyCents, compiled into the app and the game (game side: Economy/EcoMoneyCents.cs).
    internal static class EcoMoneyCentsInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.MoneyCents, Name = "Money with cents", Tab = ModTab.Economy, Category = "Economy",
            Description = "The wallet keeps the cents of every purchase and sale and shows the amount with two decimals.",
            Conflicts = { new ModConflict(ModKeys.InfiniteMoney, "Money never runs out keeps the wallet at a fixed whole amount, which leaves no cents.") },
            // Acts at every payment; switching it off discards the cents.
            Applies = ModApplies.Now,
        };
    }
}
