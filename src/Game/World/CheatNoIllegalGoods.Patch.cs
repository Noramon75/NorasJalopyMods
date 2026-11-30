using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of CheatNoIllegalGoods: catalog entry and patch sites (game side: World/CheatNoIllegalGoods.cs).
    internal static class CheatNoIllegalGoodsPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.NoIllegalGoods, Name = "No illegal goods", Tab = ModTab.Cheats, Category = "Border",
            Description = "Prevents trade goods from being banned.",
        };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["NoIllegalGoods.Compare"] = 6,
            ["NoIllegalGoods.Sign"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Boot and crate search: "good.supplyNumber != bannedNumber" with bannedNumber through
            // CheatNoIllegalGoods.BannedNumber. WineAchievementCheck (the smuggler achievement) is left as it is.
            var banned = refs.Get("CheatNoIllegalGoods", "BannedNumber");
            int compares = 0;
            foreach (var name in new[] { "PerformBootSearch", "PerformCrateSearch" })
            {
                var m = FindMethodByName(module, "BorderLogic", name);
                var il = m.Body.GetILProcessor();
                foreach (var ins in m.Body.Instructions.ToList())
                {
                    if (IsField(ins, OpCodes.Ldfld, "BorderLogic", "bannedNumber") && ins.Next.OpCode == OpCodes.Bne_Un)
                    {
                        il.InsertAfter(ins, il.Create(OpCodes.Call, banned));
                        compares++;
                    }
                }
            }
            counts["NoIllegalGoods.Compare"] = compares;
        }

        internal static void PatchSign(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["NoIllegalGoods.Sign"] = ReplaceCall(CoroutineMoveNext(module, "BorderLogic", "Start"), "BorderLogic", "SpawnSignage", refs.Get("CheatNoIllegalGoods", "Signage"));
        }
    }
}
