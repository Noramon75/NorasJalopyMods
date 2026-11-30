using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of RepairKitSites: patch sites (game side: Shared/Hooks/RepairKitSites.cs).
    internal static class RepairKitSitesPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["RepairKitUnlimited"] = 1,
            ["RepairKits.Inspect"] = 1,
            ["TyreKitAlwaysRepairs.Limit"] = 1,
            ["TyreKitAlwaysRepairs.Repaired"] = 1,
        };

        internal static void PatchUse(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // RepairKit.SpannerRot: "spannerDamageLvl + used" (the used repair budget) -> RepairKitSites.Use.
            int kit = 0;
            var rot = FindMethod(module, "RepairKit", "SpannerRot").Body.Instructions.ToList();
            for (int i = 2; i < rot.Count - 1; i++)
            {
                if (IsField(rot[i - 2], OpCodes.Ldfld, "RepairKit", "spannerDamageLvl") && rot[i].OpCode == OpCodes.Add &&
                    IsField(rot[i + 1], OpCodes.Stfld, "RepairKit", "spannerDamageLvl"))
                {
                    rot[i].OpCode = OpCodes.Call;
                    rot[i].Operand = refs.Get("RepairKitSites", "Use");
                    kit++;
                }
            }
            counts["RepairKitUnlimited"] = kit;
        }

        internal static void PatchInspect(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // RepairKit.Action(target): prefix "RepairKitSites.Inspect(this, target)" (diagnostics).
            var action0 = FindMethodByName(module, "RepairKit", "Action");
            var first0 = action0.Body.Instructions[0];
            var il0 = action0.Body.GetILProcessor();
            il0.InsertBefore(first0, il0.Create(OpCodes.Ldarg_0));
            il0.InsertBefore(first0, il0.Create(OpCodes.Ldarg_1));
            il0.InsertBefore(first0, il0.Create(OpCodes.Call, refs.Get("RepairKitSites", "Inspect")));
            counts["RepairKits.Inspect"] = 1;
        }

        internal static void PatchLimit(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // RepairKit.Action: the tyre repair kit refuses "condition >= 1.0"; the limit goes through
            // RepairKitSites.TyreLimit.
            var action = FindMethodByName(module, "RepairKit", "Action");
            var ail = action.Body.GetILProcessor();
            int limit = 0;
            foreach (var ins in action.Body.Instructions.ToList())
            {
                if (IsField(ins, OpCodes.Ldfld, "EngineComponent", "condition") && IsR4(ins.Next, 1f) && IsBge(ins.Next.Next))
                {
                    ail.InsertAfter(ins.Next, ail.Create(OpCodes.Call, refs.Get("RepairKitSites", "TyreLimit")));
                    limit++;
                }
            }
            counts["TyreKitAlwaysRepairs.Limit"] = limit;
        }

        internal static void PatchRepaired(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // EngineComponent.TyreRepairKitActions: "condition = 1.0" -> RepairKitSites.TyreRepaired(1.0, this).
            var tyreActions = FindMethod(module, "EngineComponent", "TyreRepairKitActions");
            var til = tyreActions.Body.GetILProcessor();
            int repaired = 0;
            foreach (var ins in tyreActions.Body.Instructions.ToList())
            {
                if (IsR4(ins, 1f) && IsField(ins.Next, OpCodes.Stfld, "EngineComponent", "condition"))
                {
                    var load = til.Create(OpCodes.Ldarg_0);
                    til.InsertAfter(ins, load);
                    til.InsertAfter(load, til.Create(OpCodes.Call, refs.Get("RepairKitSites", "TyreRepaired")));
                    repaired++;
                }
            }
            counts["TyreKitAlwaysRepairs.Repaired"] = repaired;
        }
    }
}
