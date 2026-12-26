namespace NorasJalopyMods
{
    // Catalog entry of FixBannedGoods, compiled into the app and the game (game side: Border/FixBannedGoods.cs).
    internal static class FixBannedGoodsInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.BannedGoodsFix, Name = "Fix: Alcohol always banned at the last borders", Tab = ModTab.Fix, Category = "Border", Group = FixGroup.World,
            Description = "The border into Turkey and the first two borders on the way home ban changing goods, as all other borders do, not always alcohol.",
            Help = "Alcohol is then banned at these posts only now and then. This matters for the Bootlegger achievement, which needs banned wine.",
            // Acts on the border posts built afterwards.
            Applies = ModApplies.NextGeneration,
        };
    }
}
