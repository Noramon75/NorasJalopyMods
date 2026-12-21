namespace NorasJalopyMods
{
    // Catalog entry of EcoMoneyCents, compiled into the app and the game (game side: Economy/EcoMoneyCents.cs).
    internal static class EcoMoneyCentsInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.MoneyCents, Name = "Money with cents", Tab = ModTab.Economy, Category = "Economy",
            Description = "The wallet keeps the cents of every purchase and sale and shows the amount with two decimals, instead of rounding every payment to whole units.",
            Help = "In the game the wallet holds whole units only: a basket of goods is paid for with the fraction cut off, so a purchase can cost almost 1 less and a sale can pay almost 1 less than the prices say.\n\nWith this mod the wallet note shows the amount with two decimals (123.45), a purchase costs exactly its price, a sale pays exactly its price, and you can buy whatever you can afford down to the cent.\n\nThe save keeps the whole units in the game's own place, so it stays valid without the mod; the cents are stored next to it and are lost when the mod is off for a save.",
            Conflicts = { new ModConflict(ModKeys.InfiniteMoney, "Money never runs out keeps the wallet at a fixed whole amount, which leaves no cents.") },
            // Acts at every payment; switching it off discards the cents.
            Applies = ModApplies.Now,
        };
    }
}
