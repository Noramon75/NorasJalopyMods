namespace NorasJalopyMods
{
    // Engine-free rules of Economy changes on Mondays (game side: Economy/EcoMondayEconomy.cs): the
    // Monday's new economy state, which is never the old one.
    internal static class EcoMondayEconomyRules
    {
        // The game's states are 1 to 5 (RouteGenerator.GenerateMarketEconomies, Random.Range(1, 6)).
        public const int First = 1, Last = 5;

        // How many states the draw chooses from: the four others, or all five when the old state is
        // none of them (a save without a valid state).
        public static int Draws(int old)
        {
            return old >= First && old <= Last ? Last - First : Last - First + 1;
        }

        // The new state for a draw in [0, Draws(old)): the states in order with the old one left out,
        // so each of the others is equally likely.
        public static int Next(int old, int draw)
        {
            int state = First + draw;
            if (old >= First && old <= Last && state >= old) { state++; }
            return state;
        }
    }
}
