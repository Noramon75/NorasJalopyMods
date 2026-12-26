namespace NorasJalopyMods
{
    // The pure rule of Jack lowers without a tyre, which the tests check without Unity.
    internal static class QolJackOnBricksRules
    {
        // Whether the jack may go down although a tyre of the jacked side is off: only when one is
        // missing and the side's fitted tyre (if any) has a tight bolt. A fitted tyre with a loose bolt
        // still sticks the jack, as in the game. A missing part of a fitted tyre (no EngineComponent)
        // counts as loose, as the game refuses then too.
        public static bool Lowers(bool frontMissing, bool rearMissing, bool frontLoose, bool rearLoose)
        {
            if (!frontMissing && !rearMissing) { return false; }
            return (frontMissing || !frontLoose) && (rearMissing || !rearLoose);
        }
    }
}
