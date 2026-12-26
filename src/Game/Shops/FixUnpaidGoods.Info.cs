namespace NorasJalopyMods
{
    // Catalog entry of FixUnpaidGoods, compiled into the app and the game (game side: Shops/FixUnpaidGoods.cs).
    internal static class FixUnpaidGoodsInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.UnpaidGoodsFix, Name = "Fix: Shop gate after paying or returning goods", Tab = ModTab.Fix, Category = "Shops", Group = FixGroup.Economy,
            Description = "A shop's gate opens only when everything you took is paid, in whatever order you pay or return the goods.",
            // Acts at every payment and every return.
            Applies = ModApplies.Now,
        };
    }
}
