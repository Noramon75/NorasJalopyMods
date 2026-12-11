namespace NorasJalopyMods
{
    // Catalog entry of EcoFuelPrice, compiled into the app and the game (game side: Economy/EcoFuelPrice.cs).
    internal static class EcoFuelPriceInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.FuelPrice, Name = "Fuel price by economy", Tab = ModTab.Economy, Category = "Economy",
            Description = "A litre of fuel costs 0.50 to 1.75 depending on the country and the trip's economy, instead of 1.00 everywhere; the pump shows the amount with cents.",
            Help = "Each country ranks the trip's economies by how cheap alcohol is there: where alcohol is plentiful fuel is cheapest, where the country only buys alcohol it is dearest. The six steps are 0.50, 0.75, 1.00, 1.25, 1.50, and 1.75 per litre, and every country has each of them in one economy.\n\nThe pump's price wheels and the till show the amount with two decimals, and the pump stops when your money would not cover another litre.",
            // The cents of the bill need the wallet's cents.
            Requires = { ModKeys.MoneyCents },
            // Read at every litre the pump counts.
            Applies = ModApplies.Now,
        };
    }
}
