namespace NorasJalopyMods
{
    // Catalog entry of FixUnpaidGoods, compiled into the app and the game (game side: Shops/FixUnpaidGoods.cs).
    internal static class FixUnpaidGoodsInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.UnpaidGoodsFix, Name = "Fix: Shop gate after paying or returning goods", Tab = ModTab.Fix, Category = "Shops", Group = FixGroup.Economy,
            Description = "A shop keeps track of the goods you took and have not paid for correctly when you pay for or return the second one first, so its gate opens only when everything is paid.",
            // Acts at every payment and every return.
            Applies = ModApplies.Now,
        };
    }
}
