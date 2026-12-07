namespace NorasJalopyMods
{
    // Catalog entry of EcoLaikaFan, compiled into the app and the game (game side: Economy/EcoLaikaFan.cs).
    internal static class EcoLaikaFanInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.LaikaFan, Name = "Laika fan", Tab = ModTab.Economy, Category = "Economy",
            Description = "After the story a fan of the Laika waits by the bins next to the Laika shop in Berlin and offers to buy your Laika; every sale makes the catalogue's parts and extras dearer.",
            Help = "He offers half the value of the car: the installed parts at their sell value (their condition lowers it) and the extras at their catalogue price. Original parts are worth nothing to him, tyres, fuel, water, paint, and cargo never count, and the offer is rounded down. With nothing but original parts he does not buy.\n\nWalk up to him to hear his offer and answer yes or no. When you sell, the game saves and you wake up at home with a fresh Laika as at the start: the car is empty, the original parts and tyres wait in the cabinets at home, the extras are gone, the right door is dented again, the paint is the original, and any cargo in the boot and on the roof rack is lost.\n\nAfter each sale the parts and extras in the Laika catalogue cost half their price more: 150 % after the first sale, 200 % after the second, and so on. The number of sales is kept in laikafan.txt in the settings folder.\n\nThe odometer, the statistics, and the achievements stay as they are.",
            // Whole numbers only: the offer is rounded down, the catalogue's prices are rounded.
            // Not one of the price steps by economy, which need the wallet with cents.
            // The fan stands, asks, and prices at once; the catalogue reads the factor at every price.
            Applies = ModApplies.Now,
        };
    }
}
