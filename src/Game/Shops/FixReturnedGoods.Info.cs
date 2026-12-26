namespace NorasJalopyMods
{
    // Catalog entry of FixReturnedGoods, compiled into the app and the game (game side: Shops/FixReturnedGoods.cs).
    internal static class FixReturnedGoodsInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.ReturnedGoodsFix, Name = "Fix: Goods stuck on the shelf after the reset lever", Tab = ModTab.Fix, Category = "Shops", Group = FixGroup.Economy,
            Description = "Goods the shop takes out of your hands, by its reset lever or when your money is short, can be picked up again.",
            // Acts whenever a good goes back to its shelf.
            Applies = ModApplies.Now,
        };
    }
}
