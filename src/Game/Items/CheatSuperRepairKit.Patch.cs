using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of CheatSuperRepairKit: catalog entry and patch sites (game side: Items/CheatSuperRepairKit.cs).
    internal static class CheatSuperRepairKitPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.SuperRepairKit, Name = "Super repair kit", Tab = ModTab.Cheats, Category = "Repairs",
            Description = "Fully restores parts and tyres with the repair kit, the tool rack spanner, or the tyre repair kit; each repair costs one normal use.",
        };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["SuperRepairKit"] = 1,
            ["SuperRepairKit.RackLevel"] = 1,
            ["SuperRepairKit.RackStep"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // RepairKit.SpannerRot: "if (missing > 1.0) missing = 1.0"; the compared 1.0 goes through
            // CheatSuperRepairKit.RepairCap (infinity = no cap).
            var rot = FindMethod(module, "RepairKit", "SpannerRot");
            var ril = rot.Body.GetILProcessor();
            int cap = 0;
            foreach (var ins in rot.Body.Instructions.ToList())
            {
                if (IsLdloc(ins, 2) && IsR4(ins.Next, 1f) && IsBle(ins.Next.Next))
                {
                    ril.InsertAfter(ins.Next, ril.Create(OpCodes.Call, refs.Get("CheatSuperRepairKit", "RepairCap")));
                    cap++;
                }
            }
            counts["SuperRepairKit"] = cap;
        }

        internal static void PatchRack(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // RepairKit.ToolRackSpannerRot: "limit = durability * spannerDamageLvl" (the rack's level
            // through CheatSuperRepairKit.RackLevel) and "condition + 1.0" (the step through CheatSuperRepairKit.RepairCap).
            var rack = FindMethod(module, "RepairKit", "ToolRackSpannerRot");
            var kil = rack.Body.GetILProcessor();
            int rackLevel = 0, rackStep = 0;
            foreach (var ins in rack.Body.Instructions.ToList())
            {
                if (IsField(ins, OpCodes.Ldfld, "RepairKit", "spannerDamageLvl") && ins.Next.OpCode == OpCodes.Mul)
                {
                    kil.InsertAfter(ins, kil.Create(OpCodes.Call, refs.Get("CheatSuperRepairKit", "RackLevel")));
                    rackLevel++;
                }
                else if (IsField(ins, OpCodes.Ldfld, "EngineComponent", "condition") && IsR4(ins.Next, 1f) && ins.Next.Next.OpCode == OpCodes.Add)
                {
                    kil.InsertAfter(ins.Next, kil.Create(OpCodes.Call, refs.Get("CheatSuperRepairKit", "RepairCap")));
                    rackStep++;
                }
            }
            counts["SuperRepairKit.RackLevel"] = rackLevel;
            counts["SuperRepairKit.RackStep"] = rackStep;
        }
    }
}
