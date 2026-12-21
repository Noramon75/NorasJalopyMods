namespace NorasJalopyMods
{
    // Pure rules of Trade prices narrower (docs/game/economy.md#trade-prices-narrower), engine-free
    // so the app-side tests can check them.
    //
    // A store draws one base price per trade good from the good's base range and derives every buy
    // and sell price from it with the factor of the good's tier in the store's country and economy
    // state (docs/trade-prices.md). Narrowing the base range therefore narrows the buy and the sell
    // range of every country, state, and tier in the same way: each end moves Share of the range
    // towards its middle, so 60 % of the width stays around the same middle.
    internal static class EcoNarrowTradeRules
    {
        // Share of a range each end moves towards the middle.
        public const float Share = 0.2f;

        // The narrowed range [lo + Share x width, hi - Share x width]; computed in double and
        // rounded once to float, so the ends of the game's ranges come out as the decimal values
        // (40 - 55 gives 43 - 52, 0.5 - 1.25 gives 0.65 - 1.1).
        public static void Narrow(float lo, float hi, out float narrowLo, out float narrowHi)
        {
            Narrow(lo, hi, Share, out narrowLo, out narrowHi);
        }

        // The same with another share (Hard mode's, BigHardModeRules.TradeShare); 0 leaves the
        // range as it is. The share is taken as its decimal value (0.2f as 0.2), so the ends come
        // out as above.
        public static void Narrow(float lo, float hi, float share, out float narrowLo, out float narrowHi)
        {
            if (share <= 0f) { narrowLo = lo; narrowHi = hi; return; }
            double width = (double)hi - lo;
            double s = System.Math.Round(share, 6);
            narrowLo = (float)System.Math.Round(lo + width * s, 6);
            narrowHi = (float)System.Math.Round(hi - width * s, 6);
        }

        // The game's tier factors on the base price (Store.Set<Country>Values), per tier 0 to 5:
        // what the player pays (0: the store sells none) and what the player receives.
        static readonly float[] BuyFactors = { 0f, 1.5f, 1f, 0.75f, 0.75f, 0.5f };
        static readonly float[] SellFactors = { 2f, 1.25f, 0.75f, 0.5f, 0.5f, 0.25f };

        public static bool KnownTier(int tier) => tier >= 0 && tier < BuyFactors.Length;

        // The buy or sell factor of a tier (0 for an unknown tier).
        public static float Factor(int tier, bool buy)
        {
            if (!KnownTier(tier)) { return 0f; }
            return buy ? BuyFactors[tier] : SellFactors[tier];
        }

        // The price range of a tier for a base range, before the game's rounding to 0.1.
        public static void TierRange(float baseLo, float baseHi, int tier, bool buy, out float lo, out float hi)
        {
            float factor = Factor(tier, buy);
            lo = baseLo * factor;
            hi = baseHi * factor;
        }
    }
}
