using System;

namespace NorasJalopyMods
{
    // When a town marker shows, engine-free for the tests: it helps to find the building, so it goes
    // once the player is close enough to see it.
    internal static class QolTownMarkersRules
    {
        // Metres between the player and the building's outline, seen from above.
        internal const float HiddenBelow = 15f;

        // The player's place and the outline's middle and half size, in game units.
        internal static bool Shown(float x, float z, float middleX, float middleZ, float halfX, float halfZ)
        {
            double dx = Math.Max(0f, Math.Abs(x - middleX) - halfX), dz = Math.Max(0f, Math.Abs(z - middleZ) - halfZ);
            return Math.Sqrt(dx * dx + dz * dz) >= HiddenBelow * QolLootMarkersRules.Units;
        }
    }
}
