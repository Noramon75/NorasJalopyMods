using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of CheatOpenDoors: catalog entry and patch sites (game side: World/CheatOpenDoors.cs).
    internal static class CheatOpenDoorsPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.OpenDoors, Name = "Open all doors", Tab = ModTab.Cheats, Category = "World access", Warning = true,
            WarningText = "Doors without a built interior may lead into unfinished areas.",
            Description = "Allows locked doors to be opened without a key.",
        };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["OpenDoors"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["OpenDoors"] = Prefix(module, "EnvironmentDoors", "Trigger", refs.Get("CheatOpenDoors", "Trigger"));
        }
    }
}
