using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixBannedGoods: patch sites (game side: Border/FixBannedGoods.cs).
    internal static class FixBannedGoodsPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["BannedGoodsFix"] = 1,
        };

        // The start coroutine of BorderLogic: in front of its one sign call (BorderLogic.SpawnSignage,
        // which Goods never banned turns into CheatNoIllegalGoods.Signage) the post on the stack gets
        // "dup; ldarg.0; ldfld $routeLvl; call FixBannedGoods.Set", so the fix sees the post and the
        // slot the game computed after the game's table has set bannedNumber.
        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            var moveNext = CoroutineMoveNext(module, "BorderLogic", "Start");
            var slot = moveNext.DeclaringType.Fields.SingleOrDefault(f => f.Name.StartsWith("$routeLvl$", System.StringComparison.Ordinal))
                ?? throw new PatchException("BorderLogic.Start: field routeLvl not found.");
            var set = refs.Get("FixBannedGoods", "Set");
            var il = moveNext.Body.GetILProcessor();
            int sites = 0;
            foreach (var ins in moveNext.Body.Instructions.ToList())
            {
                if ((ins.OpCode == OpCodes.Call || ins.OpCode == OpCodes.Callvirt) && ins.Operand is MethodReference m
                    && ((m.DeclaringType.Name == "BorderLogic" && m.Name == "SpawnSignage") || (m.DeclaringType.Name == "CheatNoIllegalGoods" && m.Name == "Signage")))
                {
                    il.InsertBefore(ins, il.Create(OpCodes.Dup));
                    il.InsertBefore(ins, il.Create(OpCodes.Ldarg_0));
                    il.InsertBefore(ins, il.Create(OpCodes.Ldfld, slot));
                    il.InsertBefore(ins, il.Create(OpCodes.Call, set));
                    sites++;
                }
            }
            counts["BannedGoodsFix"] = sites;
        }
    }
}
