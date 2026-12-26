namespace NorasJalopyMods
{
    // The levels of the performance display, in the order F9 goes through them.
    internal static class AutoStatsRules
    {
        internal const int Hidden = 0;
        internal const int Short = 1;
        internal const int Full = 2;

        internal static int Next(int level) { return level >= Full ? Hidden : level + 1; }
    }
}
