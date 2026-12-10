using System.Globalization;

namespace NorasJalopyMods
{
    // Price info and buy and sell value (docs/game/items.md): the text of the inspector notepad for
    // trade goods. Engine-free so the app-side tests can check it; the game side passes the
    // pickup's values.
    internal static class QolPriceInfoRules
    {
        // Base price range per trade good (ObjectPickup.supplyNumber 0..5), game 1.0:
        // alcohol, pharmaceuticals, coffee, textiles, tobacco, meat (docs/trade-prices.md).
        static readonly float[] BaseLo = { 40f, 15f, 1.5f, 0.5f, 10f, 3f };
        static readonly float[] BaseHi = { 55f, 20f, 3f, 1.25f, 15f, 5.5f };
        const int Bands = 7;
        const int CoffeeGood = 2;

        public static bool Known(int good) => good >= 0 && good < BaseLo.Length;

        // The base range a store draws the good's base price from (Store.RandomizeBasePrices);
        // share: as Narrower trade prices narrows it (EcoNarrowTradeRules; 0: not narrowed).
        public static void BaseRange(int good, float share, out float lo, out float hi)
        {
            lo = BaseLo[good];
            hi = BaseHi[good];
            EcoNarrowTradeRules.Narrow(lo, hi, share, out lo, out hi);
        }

        // The good whose base range holds a drawn base price, or -1. The ranges do not overlap
        // (tobacco and pharmaceuticals, meat and coffee only touch at 15 and 3).
        public static int GoodOfBase(float basePrice)
        {
            for (int good = 0; good < BaseLo.Length; good++)
            {
                if (basePrice >= BaseLo[good] && basePrice <= BaseHi[good]) { return good; }
            }
            return -1;
        }

        // Regular range over all countries and economy states; coffee sells at its buy price.
        // share: the range with Narrower trade prices at that share.
        static void Range(int good, bool buy, float share, out float lo, out float hi)
        {
            float baseLo, baseHi;
            BaseRange(good, share, out baseLo, out baseHi);
            bool buyRange = buy || good == CoffeeGood;
            lo = buyRange ? 0.5f * baseLo : 0.25f * baseLo;
            hi = buyRange ? 1.5f * baseHi : 2f * baseHi;
        }

        // How good the price is for the player: -3 (very bad) .. +3 (very good); buying cheap and
        // selling dear are good. The range is split into seven equal bands; prices outside it
        // fall into the outer bands.
        public static int Goodness(int good, float value, bool buy, float share = 0f)
        {
            float lo, hi;
            Range(good, buy, share, out lo, out hi);
            int band = (int)((value - lo) / (hi - lo) * Bands);
            if (band < 0) { band = 0; }
            if (band > Bands - 1) { band = Bands - 1; }
            int expensive = band - Bands / 2;
            return buy ? -expensive : expensive;
        }

        // One symbol per rating, so the line stays short: ">" "≫" "⋙" good,
        // "<" "≪" "⋘" bad; the middle band has none.
        static readonly string[] Good = { ">", "\u226B", "\u22D9" };
        static readonly string[] Bad = { "<", "\u226A", "\u22D8" };

        // "Ø13.80" for the average of the regular range; "" for unknown goods.
        public static string Mean(int good, bool buy, float share = 0f)
        {
            if (!Known(good)) { return ""; }
            float lo, hi;
            Range(good, buy, share, out lo, out hi);
            return "\u00D8" + Number((lo + hi) / 2f);
        }

        // The text of one notepad column for a trade good: the label, a line break, and the value
        // line. With a rating the value line is "<value> | <bad> Ø<average> <good>": a rating symbol
        // takes the place of one space, so the line has the same length for every rating
        // ("999.99 | ⋘ Ø999.99  " is 20 characters; the label holds about 23). Without a rating,
        // for an unknown good or a value of 0, the value line is the value alone. share: rated
        // against the ranges of Narrower trade prices at that share (0: the game's ranges).
        public static string Column(string label, float value, int good, bool buy, bool rated, float share = 0f)
        {
            string line = Number(value);
            if (rated && Known(good) && value > 0f)
            {
                int g = Goodness(good, value, buy, share);
                line += " | " + (g < 0 ? Bad[-g - 1] : " ") + " " + Mean(good, buy, share) + " " + (g > 0 ? Good[g - 1] : " ");
            }
            return label + ":\n" + line;
        }

        // The left label (the buy column) for a trade good; null keeps the game's text. Price
        // ratings alone rate the buy value in a shop; once purchased only the sell column is rated.
        // Buy and sell value shows the column also in a shop and rates it when ratings are on too.
        public static string Left(string label, float buy, int good, bool purchased, bool rating, bool both, float share = 0f)
        {
            if (!rating && !both) { return null; }
            return Column(Label(label, "Buy"), buy, good, true, both ? rating : rating && !purchased, share);
        }

        // The right label (the sell column); null keeps the game's text (empty). Price ratings
        // alone show it only once purchased, rated; Buy and sell value always, rated with ratings.
        public static string Right(string label, float sell, int good, bool purchased, bool rating, bool both, float share = 0f)
        {
            if (!both && !(rating && purchased)) { return null; }
            return Column(Label(label, "Sell"), sell, good, false, rating, share);
        }

        // The left label of a car part or tyre (EngineComponent) with Buy and sell value on: buy and
        // sell value on two lines, "Einkaufswert: 50.00" over "Verkaufswert: 25.00"; null keeps the
        // game's text (the sell value alone, in a shop as well). A part's prices do not depend on
        // the country, so there is no rating and no column of its own; the right label keeps the
        // part's condition.
        public static string Part(string buyLabel, string sellLabel, float buy, float sell, bool both)
        {
            if (!both) { return null; }
            return Label(buyLabel, "Buy") + ": " + Number(buy) + "\n" + Label(sellLabel, "Sell") + ": " + Number(sell);
        }

        // The game's label in its language ("Einkaufswert", "Buy Value"), each on a line of its own
        // above the value; the English word when the game has none.
        static string Label(string label, string fallback)
        {
            string l = (label ?? "").Trim();
            return l.Length > 0 ? l : fallback;
        }

        // Two decimals, invariant culture.
        static string Number(float v) => v.ToString("0.00", CultureInfo.InvariantCulture);
    }
}
