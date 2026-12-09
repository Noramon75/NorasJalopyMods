namespace NorasJalopyMods
{
    // Catalog entry of EcoPartPrices, compiled into the app and the game (game side: Economy/EcoPartPrices.cs).
    internal static class EcoPartPricesInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.PartPrices, Name = "Part prices by economy", Tab = ModTab.Economy, Category = "Economy",
            Description = "The Laika catalogue's parts and extras cost 0.8 to 1.75 times their price depending on the shop's country and the trip's economy; paints and decals keep their price.",
            Help = "Each country ranks the trip's five economies by how cheap alcohol is there: where alcohol is plentiful parts are cheapest, where the country only buys alcohol they are dearest. The five steps are 0.8, 1.0, 1.25, 1.5, and 1.75 times the catalogue price, rounded to whole numbers, and every country has each of them in one economy. The Laika shops in Berlin and at the start count as Germany.\n\nOnly the catalogue changes: a delivered part keeps its own value when you sell it.",
            // The economy mods build on the wallet with cents.
            Requires = { ModKeys.MoneyCents },
            // Read whenever the catalogue shows or adds up a price.
            Applies = ModApplies.Now,
        };
    }
}
