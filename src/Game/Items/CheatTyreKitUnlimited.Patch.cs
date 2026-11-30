using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of CheatTyreKitUnlimited: catalog entry and patch sites (game side: Items/CheatTyreKitUnlimited.cs).
    internal static class CheatTyreKitUnlimitedPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.TyreKitUnlimited, Name = "Unlimited tyre repair kit", Tab = ModTab.Cheats, Category = "Repairs",
            Description = "Keeps the tyre repair kit in your hand after each repair.",
        };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["TyreKitUnlimited"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // RepairKit.TyreRepairKitRot: kit.Destroy() -> CheatTyreKitUnlimited.TyreKitDone(kit) (same stack).
            int tyreKit = 0;
            foreach (var ins in FindMethod(module, "RepairKit", "TyreRepairKitRot").Body.Instructions)
            {
                if (ins.OpCode == OpCodes.Callvirt && ins.Operand is MethodReference m && m.DeclaringType.Name == "RepairKit" && m.Name == "Destroy")
                {
                    ins.OpCode = OpCodes.Call;
                    ins.Operand = refs.Get("CheatTyreKitUnlimited", "TyreKitDone");
                    tyreKit++;
                }
            }
            counts["TyreKitUnlimited"] = tyreKit;
        }
    }
}
