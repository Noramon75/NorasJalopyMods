namespace NorasJalopyMods
{
    // Engine-free rules of Economy changes on Mondays (game side: Economy/EcoMondayEconomy.cs): the
    // days the economy state changes and the new state, which is never the old one. Hard mode's
    // rotation uses the same rules with its own period (BigHardModeRules.RotationDays).
    internal static class EcoMondayEconomyRules
    {
        // The game's states are 1 to 5 (RouteGenerator.GenerateMarketEconomies, Random.Range(1, 6));
        // with Fix: Economy state 6 never rolled they are 1 to 6.
        public const int First = 1, Last = 5, LastWithState6 = 6;

        // The Monday mod's period: a change every seven days, on the Mondays of Weekdays.
        public const int Week = 7;

        // Whether the day counter's new value is a change day for a period of days: day 1, then
        // every period days (period 7: the Mondays, QolWeekdaysRules.IsMonday).
        public static bool IsChangeDay(int day, int period)
        {
            if (period <= 0) { return false; }
            return ((day - 1) % period + period) % period == 0;
        }

        // How many states the draw chooses from: the others of First..last, or all of them when the
        // old state is none of them (a save without a valid state).
        public static int Draws(int old) => Draws(old, Last);

        public static int Draws(int old, int last)
        {
            return old >= First && old <= last ? last - First : last - First + 1;
        }

        // The new state for a draw in [0, Draws(old, last)): the states in order with the old one left
        // out, so each of the others is equally likely.
        public static int Next(int old, int draw) => Next(old, draw, Last);

        public static int Next(int old, int draw, int last)
        {
            int state = First + draw;
            if (old >= First && old <= last && state >= old) { state++; }
            return state;
        }
    }
}
