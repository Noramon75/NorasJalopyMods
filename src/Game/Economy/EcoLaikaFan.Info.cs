namespace NorasJalopyMods
{
    // Catalog entry of EcoLaikaFan, compiled into the app and the game (game side: Economy/EcoLaikaFan.cs).
    internal static class EcoLaikaFanInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.LaikaFan, Name = "Laika fan", Tab = ModTab.Economy, Category = "Economy",
            Description = "After you have finished the story, a fan of the Laika waits in Berlin and offers to buy your Laika.",
            Help = "He offers half the value of the car: the installed parts, less when they are worn, and the extras. Original parts, tyres, fuel, water, paint, and cargo are worth nothing to him, so he won't buy these. Permanent upgrades from Restart story are not for sale and stay yours.\n\nWhen you sell, the game saves and you wake up at home with a fresh Laika as at the start. The extras, the paint, and any cargo in the boot and on the roof rack are gone. The odometer, the statistics, and the achievements stay.\n\nAfter each sale the parts and extras in the Laika catalogue cost more: 150 % after the first, 200 % after the second, and so on.",
            // Whole numbers only: the offer is rounded down, the catalogue's prices are rounded.
            // Not one of the price steps by economy, which need the wallet with cents.
            // The fan stands, asks, and prices at once; the catalogue reads the factor at every price.
            Applies = ModApplies.Now,
        };
    }
}
