using System.Globalization;

namespace NorasJalopyMods
{
    // Price info text (docs/price-info.md): "<value> (<<< Ø50.0)" when the price is bad for the
    // player, "<value> (Ø50.0 >>>)" when it is good, "(Ø50.0)" in the middle band. Engine-free so
    // the app-side tests can check it; the game side passes the pickup's values.
    internal static class PriceRating
    {
        // Base price range per trade good (ObjectPickup.supplyNumber 0..5), game 1.0:
        // alcohol, pharmaceuticals, coffee, textiles, tobacco, meat (docs/trade-prices.md).
        static readonly float[] BaseLo = { 40f, 15f, 1.5f, 0.5f, 10f, 3f };
        static readonly float[] BaseHi = { 55f, 20f, 3f, 1.25f, 15f, 5.5f };
        const int Bands = 7;
        const int CoffeeGood = 2;

        public static string Suffix(int good, float value, bool buy)
        {
            if (good < 0 || good >= BaseLo.Length || value <= 0f) { return ""; }
            // Regular range over all countries and economy states; coffee sells at its buy price.
            bool buyRange = buy || good == CoffeeGood;
            float lo = buyRange ? 0.5f * BaseLo[good] : 0.25f * BaseLo[good];
            float hi = buyRange ? 1.5f * BaseHi[good] : 2f * BaseHi[good];
            int band = (int)((value - lo) / (hi - lo) * Bands);
            if (band < 0) { band = 0; }
            if (band > Bands - 1) { band = Bands - 1; }
            int expensive = band - Bands / 2;            // -3 cheap .. +3 expensive
            int goodness = buy ? -expensive : expensive;  // buying cheap and selling dear are good
            string mean = "Ø" + ((lo + hi) / 2f).ToString("0.0", CultureInfo.InvariantCulture);
            if (goodness > 0) { return " (" + mean + " " + new string('>', goodness) + ")"; }
            if (goodness < 0) { return " (" + new string('<', -goodness) + " " + mean + ")"; }
            return " (" + mean + ")";
        }
    }
}
