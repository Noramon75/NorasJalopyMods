namespace NorasJalopyMods
{
    // Catalog entry of EcoFuelPrice, compiled into the app and the game (game side: Economy/EcoFuelPrice.cs).
    internal static class EcoFuelPriceInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.FuelPrice, Name = "Fuel price by economy", Tab = ModTab.Economy, Category = "Economy",
            Description = "A litre of fuel costs 0.50 to 1.75 depending on the country and the trip's economy.",
            Help = "Price per litre:\n\nNormal: 0.50 to 1.75\nHard: 0.75 to 2.00\nHard+: 1.25 to 2.50\n\nFuel is cheapest where alcohol is plentiful and dearest where the country only buys alcohol. The pump stops when your money would not cover another litre.\n\nMoney with cents is required and switched on with this mod.",
            // The cents of the bill need the wallet's cents.
            Requires = { ModKeys.MoneyCents },
            // Read at every litre the pump counts.
            Applies = ModApplies.Now,
        };
    }
}
