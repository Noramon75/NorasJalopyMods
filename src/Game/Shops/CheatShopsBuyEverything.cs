using static NorasJalopyMods.ModLog;
namespace NorasJalopyMods
{
    // Shops buy every good (docs/game/shops.md).
    public static class CheatShopsBuyEverything
    {
        static readonly ModSwitch buyAll = new ModSwitch(ModKeys.ShopsBuyEverything);

        internal static bool BuyAll
        {
            get
            {
                return buyAll.On;
            }
        }

        // Replaces every read of ObjectPickup.sellValue in Shop (the "we don't buy that" check, the
        // liquidity check, the sum the player is paid), in DragRigidbody (the notepad's sell line and its
        // colour) and in the Director's sold-goods log, so all of them see the same value. The game sets
        // sellValue to 0 for goods it does not buy (engine parts at condition 0, empty water bottles and
        // fuel cans); the shop refuses those at "sellValue == 0". With the mod such a good has the lowest
        // value of the rule in HelperShopRules.SellValue instead. The field itself is not
        // changed, so the game's own tiers and the other mods that read it stay as they are.
        // Hard mode's part prices (BigHardModeRules.PartSellValue: Hard+ a fixed price for a tyre or
        // engine part, Hard half the value of a tyre) and the goods Hard+ shops refuse go through the same reads.
        public static float SellValue(ObjectPickup pickup)
        {
            if ((object)pickup == null) { return 0f; }
            float sell = pickup.sellValue;
            if (BigHardMode.On && BigHardMode.Unsellable(pickup)) { return 0f; }
            if (BigHardMode.On && sell > 0f) { sell = BigHardModeRules.PartSellValue(BigHardMode.HardLevel, sell, pickup.engineString, BigHardMode.IsTyre(pickup)); }
            if (!BuyAll || sell > 0f) { return sell; }
            float value = HelperShopRules.SellValue(sell, pickup.originalSellValue, pickup.buyValue);
            Log(Level.Trace, "Shops buy every good: " + pickup.name + " is worth " + value);
            return value;
        }
    }
}
