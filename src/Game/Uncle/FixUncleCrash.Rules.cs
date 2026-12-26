namespace NorasJalopyMods
{
    // Fix: Uncle stuck after a crash (docs/game/uncle.md): when the uncle reacts to a collision.
    // Engine-free so the app-side tests can check it.
    internal static class FixUncleCrashRules
    {
        // Seconds after a reaction in which no further collision is answered: one crash makes the
        // game report several contacts within a few frames.
        public const float Cooldown = 1f;

        // An interrupting line that is set but shows no bubble for this long never started or was
        // cut off. Both must have passed: the game needs up to five frames from setting the line to
        // its bubble, which at a few frames per second takes longer than a second.
        public const float StuckSeconds = 2f;
        public const int StuckFrames = 10;

        // Whether a collision starts the uncle's reaction: not while he talks (isTalking) or a
        // collision line is pending or running (interruptConvoItem or interruptChecker not empty),
        // and not within Cooldown seconds of the last reaction.
        public static bool Reacts(bool talking, bool interruptPending, float now, float lastReaction)
        {
            if (talking || interruptPending) { return false; }
            return now - lastReaction >= Cooldown;
        }

        // Whether a set interrupting line is stuck: without a bubble for the given time and frames.
        public static bool Stuck(float seconds, int frames)
        {
            return seconds >= StuckSeconds && frames >= StuckFrames;
        }
    }
}
