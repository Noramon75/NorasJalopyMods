namespace NorasJalopyMods
{
    // Pure rules of the shop mods (docs/game/shops.md), engine-free so the app-side tests can check them.
    internal static class HelperShopRules
    {
        // The three positions of the shop stock switches (Petrol cans in shops, Tyres in shops, ...).
        public const string Game = "game";
        public const string AtLeastOne = "min";
        public const string Full = "max";

        public static System.Collections.Generic.IList<ModOption> StockOptions()
        {
            return new System.Collections.Generic.List<ModOption>
            {
                new ModOption(Game, "game", 0, SwitchTone.Off),
                new ModOption(AtLeastOne, "at least 1", 1, SwitchTone.Partial),
                new ModOption(Full, "full", 2, SwitchTone.On),
            };
        }

        public const string StockHelp = "game: as many as the game rolls, often none.\nat least 1: the game's roll, but at least one where the shop has a place for it.\nfull: every place of the shop is filled.\n\nApplies to shops stocked afterwards (the next town or petrol station, or after a load).";

        // How many of one kind a shop is stocked with: roll is the game's count, places the shop's
        // places for that kind. "game" keeps the roll as it is, "min" makes it at least one (never
        // more than the places), "max" fills every place.
        public static int Stock(string value, int roll, int places)
        {
            if (places < 0) { places = 0; }
            if (value == AtLeastOne) { return System.Math.Min(System.Math.Max(roll, 1), places); }
            if (value == Full) { return places; }
            return roll;
        }

        // Hard mode's count of one kind: draw is its own roll, kept inside [min, max] and never more
        // than the shop's places, so a kind without places stays empty.
        public static int HardStock(int min, int max, int draw, int places)
        {
            int count = System.Math.Max(min, System.Math.Min(draw, max));
            return System.Math.Max(0, System.Math.Min(count, places));
        }

        // Whether a shop (by the name of its Store object, the prefab's: PetrolStation,
        // PetrolStation_CSFR, ..., against Market, Market_CSFR, ...) is a petrol station; any other
        // name is a town shop.
        public static bool IsPetrolStation(string name)
        {
            return name != null && name.TrimStart().StartsWith("PetrolStation", System.StringComparison.OrdinalIgnoreCase);
        }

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

        // The sell value a shop pays (a shop never refuses a good). A value above 0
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
