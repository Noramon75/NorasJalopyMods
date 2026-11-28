namespace NorasJalopyMods
{
    // Pure rules of the shop mods (docs/shops.md), engine-free so the app-side tests can check them.
    internal static class ShopRules
    {
        public const int TyresPerKind = 4;

        // The hardness of a tyre prefab from its name suffix: Road_Tyre_1, Wet_Tyre_2, off_Tyre_3 give
        // 1..3 (1 = most grip, cheapest). The array order of a shop is not reliable (Market_BUL's wet
        // tyres are 1, 3, 2), so the name decides. 0 when the name has no such suffix.
        public static int Hardness(string name)
        {
            if (name == null) { return 0; }
            name = name.Trim();
            if (name.EndsWith("(Clone)", System.StringComparison.Ordinal)) { name = name.Substring(0, name.Length - 7).TrimEnd(); }
            if (name.Length < 2 || name[name.Length - 2] != '_') { return 0; }
            char c = name[name.Length - 1];
            return c >= '1' && c <= '3' ? c - '0' : 0;
        }

        // Four tyres per kind, but never more than the shop has places for
        // (the game's own roll is Random.Range(min, places + 1), so max - 1 is the number of places).
        public static int TyreCount(int max)
        {
            int places = max - 1;
            if (places < 0) { return 0; }
            return places < TyresPerKind ? places : TyresPerKind;
        }

        // The sell value a shop pays (user, 2026-11-28: a shop never refuses a good). A value above 0
        // is the game's; otherwise 34 % of the original sell value (the game's lowest tier for worn
        // parts, rounded to whole money like the game does, at least 1), else half the buy value. An
        // item without any price (key, passport, wallet, map) stays at 0, so a shop still refuses it
        // and the player cannot sell what the game needs.
        public static float SellValue(float sell, float original, float buy)
        {
            if (sell > 0f) { return sell; }
            if (original > 0f)
            {
                float tier = (float)System.Math.Round(original * 0.34f);
                return tier >= 1f ? tier : 1f;
            }
            if (buy > 0f)
            {
                float half = (float)System.Math.Round(buy / 2f, 2);
                return half > 0f ? half : 0.01f;
            }
            return 0f;
        }
    }
}
