using System.Collections.Generic;

namespace NorasJalopyMods
{
    // Moves mods.ini values of an earlier version to their current keys while the file is read, so
    // an old file still counts for the game as for the app; the app writes the current keys with the
    // next Apply. Shared by the app and the game side.
    internal static class SettingsMigration
    {
        // Keys renamed since an earlier version: old key, current key.
        internal static readonly string[,] RenamedKeys =
        {
            // No dust clouds became No particles from the car when it took in tyre smoke and exhaust.
            { "NoDustClouds", ModKeys.NoCarParticles },
        };

        public static void Apply(Dictionary<string, string> values)
        {
            for (int i = 0; i < RenamedKeys.GetLength(0); i++)
            {
                string value;
                if (!values.TryGetValue(RenamedKeys[i, 0], out value)) { continue; }
                values.Remove(RenamedKeys[i, 0]);
                // The current key wins when a file has both.
                if (!values.ContainsKey(RenamedKeys[i, 1])) { values[RenamedKeys[i, 1]] = value; }
            }
        }
    }
}
