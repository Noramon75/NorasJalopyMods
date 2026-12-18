namespace NorasJalopyMods
{
    // Fix: Uncle stuck after a crash (docs/game/uncle.md): when the uncle reacts to a collision.
    // Engine-free so the app-side tests can check it.
    internal static class FixUncleCrashRules
    {
        // Seconds after a reaction in which no further collision is answered: one crash makes the
        // game report several contacts within a few frames.
        public const float Cooldown = 1f;

        // Whether a collision starts the uncle's reaction: not while he talks (isTalking) or a
        // collision line is pending or running (interruptConvoItem or interruptChecker not empty),
        // and not within Cooldown seconds of the last reaction.
        public static bool Reacts(bool talking, bool interruptPending, float now, float lastReaction)
        {
            if (talking || interruptPending) { return false; }
            return now - lastReaction >= Cooldown;
        }
    }
}
