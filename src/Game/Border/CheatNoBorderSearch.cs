namespace NorasJalopyMods
{
    // No border search (cheat): where the papers check (BorderLogic.ReadThroughPapers) starts the
    // guard with StartCoroutine("GuardToBoot"), the patch passes the name through Guard(), which
    // returns "NoSearch" (the game's own "all OK" path that opens the gate) when the mod is on.
    // Contraband and stolen goods are only found by the boot and crate searches, so they pass.
    public static class CheatNoBorderSearch
    {
        const string Search = "GuardToBoot";
        const string NoSearch = "NoSearch";
        static bool? on;

        public static string Guard(string coroutine)
        {
            if (on == null) { on = Settings.On(ModKeys.NoBorderSearch); }
            if (coroutine == Search)
            {
                if (!on.Value)
                {
                    Messages.Log("BorderSearch.Start", "Border guard starts the search (No border search is off)");
                    return coroutine;
                }
                Messages.Log(ModKeys.NoBorderSearch, "Border search skipped (No border search)");
                return NoSearch;
            }
            return coroutine;
        }
    }
}
