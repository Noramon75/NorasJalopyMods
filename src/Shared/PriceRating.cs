using System.Globalization;

namespace NorasJalopyMods
{
    // Price info and buy and sell value (docs/price-info.md): the text of the inspector notepad for
    // trade goods. Engine-free so the app-side tests can check it; the game side passes the
    // pickup's values and the game's own labels.
    internal static class PriceRating
    {
        // Base price range per trade good (ObjectPickup.supplyNumber 0..5), game 1.0:
        // alcohol, pharmaceuticals, coffee, textiles, tobacco, meat (docs/trade-prices.md).
        static readonly float[] BaseLo = { 40f, 15f, 1.5f, 0.5f, 10f, 3f };
        static readonly float[] BaseHi = { 55f, 20f, 3f, 1.25f, 15f, 5.5f };
        const int Bands = 7;
        const int CoffeeGood = 2;

        public static bool Known(int good) => good >= 0 && good < BaseLo.Length;

        // Regular range over all countries and economy states; coffee sells at its buy price.
        static void Range(int good, bool buy, out float lo, out float hi)
        {
            bool buyRange = buy || good == CoffeeGood;
            lo = buyRange ? 0.5f * BaseLo[good] : 0.25f * BaseLo[good];
            hi = buyRange ? 1.5f * BaseHi[good] : 2f * BaseHi[good];
        }

        // How good the price is for the player: -3 (very bad) .. +3 (very good); buying cheap and
        // selling dear are good. The range is split into seven equal bands; prices outside it
        // fall into the outer bands.
        public static int Goodness(int good, float value, bool buy)
        {
            float lo, hi;
            Range(good, buy, out lo, out hi);
            int band = (int)((value - lo) / (hi - lo) * Bands);
            if (band < 0) { band = 0; }
            if (band > Bands - 1) { band = Bands - 1; }
            int expensive = band - Bands / 2;
            return buy ? -expensive : expensive;
        }

        // One symbol per rating (user, 2026-11-28), so the line stays short: ">" "≫" "⋙" good,
        // "<" "≪" "⋘" bad, "" for the middle band, unknown goods, or no price.
        static readonly string[] Good = { ">", "\u226B", "\u22D9" };
        static readonly string[] Bad = { "<", "\u226A", "\u22D8" };

        public static string Arrows(int good, float value, bool buy)
        {
            if (!Known(good) || value <= 0f) { return ""; }
            int g = Goodness(good, value, buy);
            return g > 0 ? Good[g - 1] : g < 0 ? Bad[-g - 1] : "";
        }

        // Average of the regular range, e.g. "Ø13.8"; "" for unknown goods.
        public static string Mean(int good, bool buy)
        {
            if (!Known(good)) { return ""; }
            float lo, hi;
            Range(good, buy, out lo, out hi);
            return "\u00D8" + ((lo + hi) / 2f).ToString("0.0", CultureInfo.InvariantCulture);
        }

        // The game's label shortened for the narrow price line: the first word of a label with
        // several words ("Buy Value" -> "Buy"), otherwise the first four letters and a dot
        // ("Einkaufswert" -> "Eink.").
        public static string Short(string label)
        {
            string l = (label ?? "").Trim();
            int space = l.IndexOf(' ');
            if (space > 0) { return l.Substring(0, space); }
            return l.Length > 5 ? l.Substring(0, 4) + "." : l;
        }

        // The notepad text for a trade good. The game writes "<sell label> : <sell>\n(<buy label> :
        // <buy>)" for a purchased good and "<buy label> : <buy>" otherwise.
        // rating (Price info): the relevant line, buy in the shop and sell once purchased, gets the
        // rating symbol and the average of the regular range. both (Buy and sell value): both
        // lines, buy first, without the brackets, each rated when rating is on too. Neither: null
        // (keep the game's text). The notepad's price label is only about 23 characters wide (a
        // longer line wraps and shrinks the font), so the labels are shortened and the rating is
        // one symbol: "Verk.: 999.99 ⋘ Ø99.9" (user, 2026-11-28).
        public static string Notepad(string buyLabel, string sellLabel, float buy, float sell, int good, bool purchased, bool rating, bool both)
        {
            if (!rating && !both) { return null; }
            string buyText = Short(buyLabel) + ": " + Number(buy);
            string sellText = Short(sellLabel) + ": " + Number(sell);
            if (both)
            {
                if (rating)
                {
                    buyText += Detail(good, buy, true);
                    sellText += Detail(good, sell, false);
                }
                return buyText + "\n" + sellText;
            }
            if (purchased)
            {
                return sellText + Detail(good, sell, false) + "\n(" + buyText + ")";
            }
            return buyText + Detail(good, buy, true);
        }

        // " ⋘ Ø7.8", or " Ø7.8" in the middle band; "" without a price or for unknown goods.
        static string Detail(int good, float value, bool buy)
        {
            if (!Known(good) || value <= 0f) { return ""; }
            string arrows = Arrows(good, value, buy);
            return (arrows.Length == 0 ? "" : " " + arrows) + " " + Mean(good, buy);
        }

        // Like the game's float.ToString() in the game (Mono, invariant format).
        static string Number(float v) => v.ToString(CultureInfo.InvariantCulture);
    }
}
