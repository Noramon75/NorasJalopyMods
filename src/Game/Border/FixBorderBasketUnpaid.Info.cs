namespace NorasJalopyMods
{
    // Catalog entry of FixBorderBasketUnpaid, compiled into the app and the game (game side: Border/FixBorderBasketUnpaid.cs).
    internal static class FixBorderBasketUnpaidInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.BorderBasketUnpaidFix, Name = "Fix: Unpaid items in baskets in the border search", Tab = ModTab.Fix, Category = "Border", Group = FixGroup.World,
            Description = "The border search also finds unpaid items such as oil in the baskets in the boot and on the roof rack.",
            // Acts at the next boot search.
            Applies = ModApplies.Now,
        };
    }
}
