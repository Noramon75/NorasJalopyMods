namespace NorasJalopyMods
{
    // Fix: Border search checks every slot size (docs/game/border.md). Engine-free so the app-side
    // tests can check it.
    internal static class FixBorderEverySlotRules
    {
        public enum Find { Ignore, Banned, Stolen }

        // BorderLogic.searchState at the boot: 1 is the boot search, which the fix completes; 2 is
        // the crate search of the game's roll, which checks only the small slots and stays as it is.
        public static bool Completes(int searchState)
        {
            return searchState == 1;
        }

        // The game's test of an item in a small slot: a trade good is taken when it is banned at
        // the post, any other item when it is unpaid. Items a search is already taking (leaving),
        // parts fitted somewhere, and the player's key, passport, and wallet are not goods.
        public static Find Classify(bool leaving, bool fitted, bool personal, bool tradeGood, bool banned, bool purchased)
        {
            if (leaving || fitted || personal) { return Find.Ignore; }
            if (tradeGood) { return banned ? Find.Banned : Find.Ignore; }
            return purchased ? Find.Ignore : Find.Stolen;
        }

        // A container (basket, crate) the guard would take stays while it still holds items that
        // are not taken, so the player's own goods are not destroyed with it.
        public static bool Keeps(Find found, int itemsStaying)
        {
            return found != Find.Ignore && itemsStaying > 0;
        }
    }
}
