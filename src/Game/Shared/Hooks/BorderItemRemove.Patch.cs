using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of BorderItemRemove: patch sites (game side: Shared/Hooks/BorderItemRemove.cs).
    internal static class BorderItemRemovePatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["BorderItemRemove"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Prefix BorderItemRemove.Before(this) in ObjectPickup.BorderRemoveFromInventory.
            counts["BorderItemRemove"] = Prefix(module, "ObjectPickup", "BorderRemoveFromInventory", refs.Get("BorderItemRemove", "Before"));
        }
    }
}
