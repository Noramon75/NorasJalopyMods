using UnityEngine;

namespace NorasJalopyMods
{
    // Narrower trade prices (docs/game/economy.md#narrower-trade-prices): every market and petrol
    // station draws one base price per trade good in Store.RandomizeBasePrices,
    // Random.Range(lo, hi) from the good's base range, and derives all its buy and sell prices
    // from it (tier factor, then the game's rounding to 0.1 in Store.PriceRounding). The patch
    // sends those six draws through BaseRange, which narrows the range while the mod is on
    // (EcoNarrowTradeRules). The draw stays one Random.Range call, so the game's random sequence
    // is the same with the mod on or off.
    public static class EcoNarrowTrade
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.NarrowTrade);

        internal static bool On { get { return on.On; } }

        // A base price draw of Store.RandomizeBasePrices.
        public static float BaseRange(float lo, float hi)
        {
            if (on.On) { EcoNarrowTradeRules.Narrow(lo, hi, out lo, out hi); }
            return Random.Range(lo, hi);
        }
    }
}
