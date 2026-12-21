using static NorasJalopyMods.ModLog;
namespace NorasJalopyMods
{
    // Car search is skipped (cheat): where the papers check (BorderLogic.ReadThroughPapers) starts the
    // guard with StartCoroutine("GuardToBoot"), the patch passes the name through Guard(), which
    // returns "NoSearch" (the game's own "all OK" path that opens the gate) when the mod is on.
    // Contraband and stolen goods are only found by the boot and crate searches, so they pass.
    public static class CheatNoBorderSearch
    {
        const string Search = "GuardToBoot";
        const string NoSearch = "NoSearch";
        static readonly ModSwitch on = new ModSwitch(ModKeys.NoBorderSearch);

        public static string Guard(string coroutine)
        {
            if (coroutine == Search)
            {
                if (!on.On)
                {
                    Log(Level.Info, "Border guard starts the search (Car search is skipped is off)");
                    return coroutine;
                }
                Log(Level.Info, "Border search skipped (Car search is skipped)");
                return NoSearch;
            }
            return coroutine;
        }
    }
}
