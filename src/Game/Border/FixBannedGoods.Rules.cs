namespace NorasJalopyMods
{
    // The banned trade good of a border post (BorderLogic.bannedNumber) per table slot and economy
    // state, engine-free so the app-side tests can check it (docs/game/border.md#banned-goods-at-the-borders).
    // Goods are ObjectPickup.supplyNumber: 0 alcohol, 1 pharmaceuticals, 2 coffee, 3 textiles,
    // 4 tobacco, 5 meat.
    internal static class FixBannedGoodsRules
    {
        public const int Slots = 7;
        public const int States = 6;

        // The slots BorderLogic.Start has entries for; the others keep the post's scene value 0.
        public const int GameSlots = 5;

        // Row: economy state 1 to 6; column: slot 0 to 6. Slots 0 to 4 are the game's table. Slot 5
        // holds the good missing from the row's slots 0 to 4, so slots 0 to 5 form a Latin square
        // (every good once per row and once per column); slot 6 differs from slot 5 in every state
        // and has every good once in its column.
        static readonly int[,] Table =
        {
            { 4, 0, 1, 2, 5, 3, 5 },
            { 3, 1, 0, 4, 2, 5, 0 },
            { 0, 5, 4, 1, 3, 2, 1 },
            { 2, 4, 5, 3, 0, 1, 4 },
            { 1, 3, 2, 5, 4, 0, 2 },
            { 5, 2, 3, 0, 1, 4, 3 },
        };

        // The banned good of a slot in an economy state; -1 outside the table.
        public static int Banned(int slot, int state)
        {
            if (slot < 0 || slot >= Slots || state < 1 || state > States) { return -1; }
            return Table[state - 1, slot];
        }

        // The good the fix sets for a post at this slot, or -1 where the game's own entry stays
        // (slots 0 to 4) or there is no entry at all.
        public static int Fixed(int slot, int state) => slot >= GameSlots ? Banned(slot, state) : -1;
    }
}
