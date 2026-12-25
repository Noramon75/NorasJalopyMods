namespace NorasJalopyMods
{
    // Catalog entry of EcoPartPrices, compiled into the app and the game (game side: Economy/EcoPartPrices.cs).
    internal static class EcoPartPricesInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.PartPrices, Name = "Part prices by economy", Tab = ModTab.Economy, Category = "Economy",
            Description = "The Laika catalogue's parts and extras cost 0.8 to 1.75 times their price depending on the current country and economy level.",
            // The economy mods build on the wallet with cents.
            Requires = { ModKeys.MoneyCents },
            // Read whenever the catalogue shows or adds up a price.
            Applies = ModApplies.Now,
        };
    }
}
