using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolLootMarkers: patch sites (game side: Loot/QolLootMarkers.cs).
    internal static class QolLootMarkersPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["LootMarkers.Crate"] = 1,
            ["LootMarkers.LockedCrate"] = 1,
            ["LootMarkers.Wreck"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["LootMarkers.Crate"] = Prefix(module, "BoxLogic", "Update", refs.Get("QolLootMarkers", "Crate"));
            counts["LootMarkers.LockedCrate"] = Prefix(module, "padLock", "Update", refs.Get("QolLootMarkers", "LockedCrate"));
            // abandonCar.Start returns the coroutine; the prefix runs when the wreck starts.
            counts["LootMarkers.Wreck"] = Prefix(module, "abandonCar", "Start", refs.Get("QolLootMarkers", "Wreck"));
        }
    }
}
