namespace NorasJalopyMods
{
    // Fix: Economy state 6 never rolled (key EconomyState6Fix). RouteGenerator.GenerateMarketEconomies
    // rolls the trip's economy state with Random.Range(1, 6), so 1 to 5, while the method's own
    // "economyState == 6" branch, the sixth tables of Store.Set<Country>Values, and the sixth row of
    // the border table in BorderLogic.Start are complete (docs/game/world.md). With the fix the
    // roll's exclusive upper bound is 7, and the newspaper's state 6 headline is called.
    public static class FixEconomyState6
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.EconomyState6Fix);

        // Also read by the economy rotation of Economy changes on Mondays and Hard mode, which then
        // draws among 1 to 6.
        internal static bool On { get { return on.On; } }

        // Behind the "ldc.i4.6" of the roll in GenerateMarketEconomies: the exclusive upper bound.
        public static int RollEnd(int gameEnd) => on.On ? 7 : gameEnd;

        // Behind the second "economyState == 5" of each chain in the Newspaper.Start coroutine,
        // which is meant to be 6: the state whose headline calls EconomyState6(_FromStart).
        public static int NewspaperState(int gameState) => on.On ? 6 : gameState;
    }
}
