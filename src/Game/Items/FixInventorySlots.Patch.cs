using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixInventorySlots: patch sites (game side: Items/FixInventorySlots.cs).
    internal static class FixInventorySlotsPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["InventorySlotsFix"] = 2,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Prefix FixInventorySlots.BeforePlace(this) in InventoryLogic.Trigger and InventoryLogic.InstantTrigger.
            MethodReference hook = refs.Get("FixInventorySlots", "BeforePlace");
            counts["InventorySlotsFix"] = Prefix(module, "InventoryLogic", "Trigger", hook) + Prefix(module, "InventoryLogic", "InstantTrigger", hook);
        }
    }
}
