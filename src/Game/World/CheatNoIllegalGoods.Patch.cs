using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of CheatNoIllegalGoods: patch sites (game side: World/CheatNoIllegalGoods.cs).
    internal static class CheatNoIllegalGoodsPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["NoIllegalGoods.Compare"] = 6,
            ["NoIllegalGoods.Sign"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Boot and crate search: the compare "good.supplyNumber != bannedNumber" (ldfld bannedNumber;
            // bne.un T) becomes "!CheatNoIllegalGoods.IsBanned(supplyNumber, bannedNumber, this)"
            // (ldfld bannedNumber; ldarg.0; call IsBanned; brfalse T), so the hook decides whether the
            // good is banned: none with Goods never banned, also Hard+'s second good. The branch target
            // stays. WineAchievementCheck (the smuggler achievement) is left as it is.
            var banned = refs.Get("CheatNoIllegalGoods", "IsBanned");
            int compares = 0;
            foreach (var name in new[] { "PerformBootSearch", "PerformCrateSearch" })
            {
                var m = FindMethodByName(module, "BorderLogic", name);
                var il = m.Body.GetILProcessor();
                foreach (var ins in m.Body.Instructions.ToList())
                {
                    if (IsField(ins, OpCodes.Ldfld, "BorderLogic", "bannedNumber") && ins.Next.OpCode == OpCodes.Bne_Un)
                    {
                        var compare = ins.Next;
                        compare.OpCode = OpCodes.Brfalse;
                        var self = il.Create(OpCodes.Ldarg_0);
                        il.InsertAfter(ins, self);
                        il.InsertAfter(self, il.Create(OpCodes.Call, banned));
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
