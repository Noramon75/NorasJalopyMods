using System;
using System.Globalization;

namespace NorasJalopyMods
{
    // Rules of CheatHighAcceleration, shared by the game side, the catalog, and the tests.
    internal static class CheatHighAccelerationRules
    {
        // The choices, as written to mods.ini: 1.5 to 5 times the game's torque in steps of 0.5
        // (1, the game's own, is the switch's off position).
        internal static readonly string[] Factors = { "1.5", "2", "2.5", "3", "3.5", "4", "4.5", "5" };
        internal const string Default = "3";

        // The factor for a mods.ini value: 1 (the game) for "game", a missing, or an unknown value.
        internal static float Factor(string value)
        {
            if (string.IsNullOrEmpty(value)) { return 1f; }
            string v = value.Trim();
            foreach (string f in Factors)
            {
                if (string.Equals(f, v, StringComparison.Ordinal)) { return float.Parse(f, CultureInfo.InvariantCulture); }
            }
            return 1f;
        }
    }
}
