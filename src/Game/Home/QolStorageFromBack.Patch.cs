using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolStorageFromBack: patch sites (game side: Home/QolStorageFromBack.cs).
    internal static class QolStorageFromBackPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["StorageFromBack"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["StorageFromBack"] = Prefix(module, "ShelfInventoryTweens", "Start", refs.Get("QolStorageFromBack", "Turn"));
        }
    }
}
