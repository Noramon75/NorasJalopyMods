using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Always searched at the border, a part of Hard mode's border control (docs/game/border.md).
    // BorderLogic.ReadThroughPapers rolls between no search (StartCoroutine("NoSearch")), the boot
    // search (searchState 1), and the crate search (searchState 2, single slots only, no baskets).
    // With the mod on, each "NoSearch" of that roll goes through Coroutine and becomes
    // "GuardToBoot", and Arrived (from the prefix BorderGuardArrived of GuardArrivedAtBoot) sets searchState 1, so every check
    // is the boot search, which covers the boot, the roof rack, and the baskets. A search without
    // goods still ends in NoSearch, which charges the driving fine and opens the gate; the game
    // leaves the guard behind the car then (HelperBorderGuard), so GateOpening (from the prefix of
    // OpenGate) sends him back to his place.
    public static class BigBorderAlwaysSearch
    {
        const string NoSearch = "NoSearch";
        const string Search = "GuardToBoot";
        static readonly ModSwitch on = new ModSwitch(ModKeys.BorderAlwaysSearch);

        // The coroutine name of the roll's StartCoroutine("NoSearch").
        public static string Coroutine(string coroutine)
        {
            if (coroutine != NoSearch || !on.On) { return coroutine; }
            Log(Level.Info, "Always searched at the border: the guard goes to the boot instead of waving the car through");
            return Search;
        }

        // Start of BorderLogic.OpenGate (through BorderOpenGate): a guard left at the boot walks
        // back to his place.
        public static void GateOpening(BorderLogic border)
        {
            if (!on.On || !HelperBorderGuard.AtBoot(border)) { return; }
            HelperBorderGuard.ToPost(border, "Always searched at the border");
        }

        // Start of BorderLogic.GuardArrivedAtBoot (through BorderGuardArrived): the boot search,
        // whatever the roll chose.
        public static void Arrived(BorderLogic border)
        {
            if (!on.On || (object)border == null || border.searchState == 1) { return; }
            Log(Level.Info, "Always searched at the border: boot search instead of search state " + border.searchState);
            border.searchState = 1;
        }
    }
}
