using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of CheatTyreKitAlwaysRepairs: catalog entry and patch sites (game side: Items/CheatTyreKitAlwaysRepairs.cs).
    internal static class CheatTyreKitAlwaysRepairsPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.TyreKitAlwaysRepairs, Name = "Tyre repair kit always repairs", Tab = ModTab.Cheats, Category = "Repairs",
            Description = "Repairs any tyre by a third of a new tyre, also unmounted tyres.",
        };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["TyreKitAlwaysRepairs"] = 1,
            ["TyreKitAlwaysRepairs.Loose"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // EngineComponent.TyreRepairKitActions: tyrePopCondition = Random.Range(0, 0.5) -> CheatTyreKitAlwaysRepairs.PopCondition.
            counts["TyreKitAlwaysRepairs"] = Swap(FindMethod(module, "EngineComponent", "TyreRepairKitActions"),
                "System.Single UnityEngine.Random::Range(System.Single,System.Single)", refs.Get("CheatTyreKitAlwaysRepairs", "PopCondition"));
        }

        internal static void PatchLoose(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // RepairKit.Action: the tyre repair kit refuses unless "tyre.isInEngine == 1"; the value
            // goes through CheatTyreKitAlwaysRepairs.InEngine.
            var inEngine = refs.Get("CheatTyreKitAlwaysRepairs", "InEngine");
            var action = FindMethodByName(module, "RepairKit", "Action");
            var ail = action.Body.GetILProcessor();
            int loose = 0;
            foreach (var ins in action.Body.Instructions.ToList())
            {
                if (IsField(ins, OpCodes.Ldfld, "ObjectPickup", "isInEngine") && ins.Next.OpCode == OpCodes.Ldc_I4_1 && ins.Next.Next.OpCode == OpCodes.Bne_Un)
                {
                    ail.InsertAfter(ins, ail.Create(OpCodes.Call, inEngine));
                    loose++;
                }
            }
            counts["TyreKitAlwaysRepairs.Loose"] = loose;
        }
    }
}
