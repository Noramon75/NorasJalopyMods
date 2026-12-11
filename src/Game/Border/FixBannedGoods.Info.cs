namespace NorasJalopyMods
{
    // Catalog entry of FixBannedGoods, compiled into the app and the game (game side: Border/FixBannedGoods.cs).
    internal static class FixBannedGoodsInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.BannedGoodsFix, Name = "Fix: Alcohol always banned at the last borders", Tab = ModTab.Fix, Category = "Border", Group = FixGroup.World,
            Description = "The border into Turkey and the first two borders on the way home ban a good that depends on the economy state, as all other borders do; the game always bans alcohol there.",
            Help = "Each border post looks up its banned good in a table by its place on the route and the trip's economy state. The game's table ends too early: the post into Turkey and the posts out of Istanbul and out of Malko Tarnovo on the way home find no entry and always ban alcohol.\n\nWith the fix these posts ban a good from a completed table, one per economy state, so every good is banned there in one state. Alcohol, and with it the Bootlegger achievement, which needs banned wine, then comes up at these posts in one state only.\n\nThe post's good is set when the post is built.",
            // Acts on the border posts built afterwards.
            Applies = ModApplies.NextGeneration,
        };
    }
}
