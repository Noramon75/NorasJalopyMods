using UnityEngine;

namespace NorasJalopyMods
{
    // Trade prices narrower (docs/game/economy.md#trade-prices-narrower): every market and petrol
    // station draws one base price per trade good in Store.RandomizeBasePrices,
    // Random.Range(lo, hi) from the good's base range, and derives all its buy and sell prices
    // from it (tier factor, then the game's rounding to 0.1 in Store.PriceRounding). The patch
    // sends those six draws through BaseRange, which narrows the range while the mod is on
    // (EcoNarrowTradeRules). The draw stays one Random.Range call, so the game's random sequence
    // is the same with the mod on or off.
    public static class EcoNarrowTrade
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.NarrowTrade);

        // On by its own switch or by Hard mode, which sets its share (BigHardModeRules.TradeShare)
        // and wins over the mod's own.
        internal static bool On { get { return on.On || BigHardMode.On; } }

        // The share each end of a base range moves to the middle; 0 while the mod is off.
        internal static float Share
        {
            get
            {
                if (BigHardMode.On) { return BigHardMode.TradeShare; }
                return on.On ? EcoNarrowTradeRules.Share : 0f;
            }
        }

        // A base price draw of Store.RandomizeBasePrices.
        public static float BaseRange(float lo, float hi)
        {
            EcoNarrowTradeRules.Narrow(lo, hi, Share, out lo, out hi);
            return Random.Range(lo, hi);
        }
    }
}
