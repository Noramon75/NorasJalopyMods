using System;
using System.Collections.Generic;

namespace NorasJalopyMods
{
    // Moves mods.ini values of an earlier version to their current keys and values while the file is read, so
    // an old file still counts for the game as for the app; the app writes the current keys with the
    // next Apply. Shared by the app and the game side.
    internal static class SettingsMigration
    {
        // Keys renamed since an earlier version: old key, current key.
        internal static readonly string[,] RenamedKeys =
        {
            // No dust clouds became Car particles removed when it took in tyre smoke and exhaust.
            { "NoDustClouds", ModKeys.NoCarParticles },
            // Always room 1A became Motel room with a choice of the room.
            { "MotelRoom1A", ModKeys.MotelRoom },
            // Four tyres per kind became Tyres in shops with three positions.
            { "FourTyresPerKind", ModKeys.ShopTyres },
        };

        // Values of a switch that became a mod with options: key, old value (case-insensitive), current value.
        internal static readonly string[,] MappedValues =
        {
            // Route selected automatically became a three-way switch; on chose routes both ways.
            { ModKeys.AutoRoute, "1", QolAutoRouteInfo.Both },
            { ModKeys.AutoRoute, "true", QolAutoRouteInfo.Both },
            { ModKeys.AutoRoute, "0", "game" },
            { ModKeys.AutoRoute, "false", "game" },
            // Always room 1A: on meant room 1A.
            { ModKeys.MotelRoom, "1", "1a" },
            { ModKeys.MotelRoom, "true", "1a" },
            { ModKeys.MotelRoom, "0", "game" },
            { ModKeys.MotelRoom, "false", "game" },
            // Acceleration boosted: on meant three times the torque.
            { ModKeys.HighAcceleration, "1", CheatHighAccelerationRules.Default },
            { ModKeys.HighAcceleration, "true", CheatHighAccelerationRules.Default },
            { ModKeys.HighAcceleration, "0", "game" },
            { ModKeys.HighAcceleration, "false", "game" },
            // Four tyres per kind: on meant tyres of one hardness per shop, now every place (full).
            { ModKeys.ShopTyres, "1", HelperShopRules.Full },
            { ModKeys.ShopTyres, "true", HelperShopRules.Full },
            { ModKeys.ShopTyres, "0", HelperShopRules.Game },
            { ModKeys.ShopTyres, "false", HelperShopRules.Game },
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
            for (int i = 0; i < MappedValues.GetLength(0); i++)
            {
                string value;
                if (values.TryGetValue(MappedValues[i, 0], out value) && string.Equals(value, MappedValues[i, 1], StringComparison.OrdinalIgnoreCase))
                {
                    values[MappedValues[i, 0]] = MappedValues[i, 2];
                }
            }
        }
    }
}
