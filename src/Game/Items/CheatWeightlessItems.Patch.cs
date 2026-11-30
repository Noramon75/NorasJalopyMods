using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of CheatWeightlessItems: catalog entry and patch sites (game side: Items/CheatWeightlessItems.cs).
    internal static class CheatWeightlessItemsPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.WeightlessItems, Name = "Weightless items", Tab = ModTab.Cheats, Category = "Driving",
            Description = "Goods, parts, crates, and other items in the car add no weight. Installed car parts keep their weight.",
        };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["WeightlessItems.Load"] = 68,
            ["WeightlessItems.Inventory"] = 40,
            ["WeightlessItems.Pickup"] = 8,
            ["WeightlessItems.Manual"] = 3,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Every read of ObjectPickup.rigidMass that goes into a weight sum becomes
            // CheatWeightlessItems.Weight(pickup) (same stack: an ObjectPickup in, a float out); the reads that
            // set Rigidbody.mass (DragRigidbody, Shop) keep the item's physics mass.
            var weight = refs.Get("CheatWeightlessItems", "Weight");
            counts["WeightlessItems.Load"] = SwapFloatField(module, "mainMenu", "ObjectPickup", "rigidMass", weight, SetsMass);
            counts["WeightlessItems.Inventory"] = SwapFloatField(module, "InventoryLogic", "ObjectPickup", "rigidMass", weight, SetsMass);
            counts["WeightlessItems.Pickup"] = SwapFloatField(module, "ObjectPickup", "ObjectPickup", "rigidMass", weight, SetsMass);
            counts["WeightlessItems.Manual"] = SwapFloatField(module, "ManualStorage", "ObjectPickup", "rigidMass", weight, SetsMass);
        }

        // A read of ObjectPickup.rigidMass that sets Rigidbody.mass (it keeps the physics mass).
        internal static bool SetsMass(Instruction ins) =>
            ins.Next != null && (ins.Next.OpCode == OpCodes.Callvirt || ins.Next.OpCode == OpCodes.Call)
            && ins.Next.Operand is MethodReference next && next.Name == "set_mass";
    }
}
