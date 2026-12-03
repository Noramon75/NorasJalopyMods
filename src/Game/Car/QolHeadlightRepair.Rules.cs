namespace NorasJalopyMods
{
    // Repaired headlights: the flicker value. Engine-free so the app-side tests can check it.
    internal static class QolHeadlightRepairRules
    {
        // CarLogic.FlickerLight switches the right front light off when its randomizer is 0; any
        // other value keeps it on.
        public static int Randomizer(bool on, int randomizer)
        {
            return on ? 1 : randomizer;
        }
    }
}
