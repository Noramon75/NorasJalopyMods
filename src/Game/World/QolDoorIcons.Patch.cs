using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolDoorIcons: patch sites (game side: World/QolDoorIcons.cs).
    internal static class QolDoorIconsPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["DoorIcons"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["DoorIcons"] = Prefix(module, "EnvironmentDoors", "Update", refs.Get("QolDoorIcons", "Tick"));
        }
    }
}
