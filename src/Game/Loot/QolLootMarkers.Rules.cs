using System;

namespace NorasJalopyMods
{
    // How strongly a crate or wreck marker shows at a distance, engine-free for the tests: full near
    // the player, then 5 % less with every step, nothing from the far end on. Hard mode sees less far.
    internal static class QolLootMarkersRules
    {
        // Game units per metre.
        internal const float Units = 2.5f;
        // Right in front of the player the marker would only be in the way.
        internal const float HiddenBelow = 3f;
        const int Steps = 20;

        // Metres up to which the marker shows in full, and from which it is gone.
        internal static float FullTo(bool hard) { return hard ? 20f : 50f; }
        internal static float GoneFrom(bool hard) { return hard ? 150f : 500f; }

        // The marker's alpha (0 to 1) at this distance in metres.
        internal static float Alpha(float metres, bool hard)
        {
            float full = FullTo(hard), gone = GoneFrom(hard);
            if (metres < HiddenBelow || metres >= gone) { return 0f; }
            if (metres <= full) { return 1f; }
            float step = (gone - full) / Steps;
            return Math.Max(0f, 1f - (float)Math.Ceiling((metres - full) / step) / Steps);
        }
    }
}
