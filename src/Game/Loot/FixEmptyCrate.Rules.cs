namespace NorasJalopyMods
{
    // Fix: Empty crate does not unfold when opened: when an opened crate is made to unfold. Engine-free
    // so the app-side tests can check it.
    internal static class FixEmptyCrateRules
    {
        // An opened crate that holds no items and has not unfolded yet. A crate whose last item was
        // taken has unfolded already (BoxContents.RemoveContent).
        public static bool ShouldUnfold(int spawnedItems, bool unfolded)
        {
            return spawnedItems <= 0 && !unfolded;
        }

        // The opening has played: the animator is in the opening state (entered, no transition
        // running) and its clip has reached its end (normalized time 1).
        public static bool OpeningPlayed(bool inOpening, bool inTransition, float normalizedTime)
        {
            return inOpening && !inTransition && normalizedTime >= 1f;
        }
    }
}
