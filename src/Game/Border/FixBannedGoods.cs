using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Fix: Alcohol always banned at the last borders (key BannedGoodsFix). BorderLogic.Start takes the table
    // slot from the route level (minus 1 after continuing a game in a town) and sets bannedNumber
    // from its table for slots 0 to 4 only; at slots 5 and 6 (the post into Turkey and the homebound
    // posts out of Istanbul and Malko Tarnovo) the post keeps its scene value 0, alcohol, in every economy state
    // (docs/game/border.md#banned-goods-at-the-borders). With the fix those slots take the good of
    // FixBannedGoodsRules before the sign is spawned.
    public static class FixBannedGoods
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.BannedGoodsFix);

        // In BorderLogic.Start, after the game's table and in front of the sign: the post and the
        // slot the game computed.
        // Hard mode looks the goods up by border from the same table (BigHardMode.BannedGoods) and
        // wins over the fix.
        public static void Set(BorderLogic border, int slot)
        {
            if (border == null || border.director == null || (!on.On && !BigHardMode.On)) { return; }
            RouteGenerator route = (RouteGenerator)border.director.GetComponent(typeof(RouteGenerator));
            if (route == null) { return; }
            if (BigHardMode.On) { BigHardMode.BannedGoods(border, route, slot); return; }
            int good = FixBannedGoodsRules.Fixed(slot, route.economyState);
            if (good < 0) { return; }
            Log(Level.Debug, "Fix: banned good at slot " + slot + ", economy state " + route.economyState + ": " + border.bannedNumber + " -> " + good);
            border.bannedNumber = good;
        }
    }
}
