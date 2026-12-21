using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixBorderBasketUnpaid: patch sites (game side: Border/FixBorderBasketUnpaid.cs).
    internal static class FixBorderBasketUnpaidPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["BorderBasketUnpaidFix"] = 2,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["BorderBasketUnpaidFix"] = BasketLoops(FindMethod(module, "BorderLogic", "PerformBootSearch"), refs.Get("FixBorderBasketUnpaid", "On"));
        }

        // The goods inside a basket (the loops after "ObjectPickup.objectID != 210") read
        //   ldfld isTradeGood; brfalse END
        //   ... ldfld supplyNumber; ldarg.0; ldfld bannedNumber; bne.un UNPAID
        //   ... banned: found, removed; br END
        //   UNPAID: ... ldfld isPurchased; brtrue END ... stolen: found, removed
        //   END:
        // The loops over single slots have the unpaid test as the target of the brfalse. A site is
        // an isTradeGood test whose brfalse target END lies behind an isPurchased read of its own
        // trade-good branch. It becomes
        //   ldfld isTradeGood; brtrue TRADE; call On; brfalse END; br UNPAID; TRADE: ...
        // so an item that is not a trade good goes to the game's unpaid test while the mod is on.
        // The order against other mods' patches of the method does not matter: the sites are found
        // by their shape; Stolen goods are ignored and Goods never banned only add a call behind a field read.
        // The compare's right operand: ldfld bannedNumber, which Goods never banned' hook (a call) may follow.
        static bool ReadsBannedNumber(Instruction compare)
        {
            var back = compare.Previous;
            for (int i = 0; i < 2 && back != null; i++, back = back.Previous)
            {
                if (IsField(back, OpCodes.Ldfld, "BorderLogic", "bannedNumber")) { return true; }
            }
            return false;
        }

        internal static int BasketLoops(MethodDefinition method, MethodReference on)
        {
            var il = method.Body.GetILProcessor();
            var list = method.Body.Instructions;
            int n = 0;
            foreach (var test in list.Where(i => IsField(i, OpCodes.Ldfld, "ObjectPickup", "isTradeGood")).ToList())
            {
                var branch = test.Next;
                if (branch == null || (branch.OpCode != OpCodes.Brfalse && branch.OpCode != OpCodes.Brfalse_S)) { continue; }
                var end = (Instruction)branch.Operand;
                int from = list.IndexOf(branch), to = list.IndexOf(end);
                if (to <= from) { continue; }
                // The unpaid test inside the trade-good branch: its isPurchased read, found through the
                // "bne.un" of the banned test just before it (the compare of supplyNumber with bannedNumber).
                Instruction unpaid = null;
                for (int i = from + 1; i < to; i++)
                {
                    var ins = list[i];
                    if ((ins.OpCode == OpCodes.Bne_Un || ins.OpCode == OpCodes.Bne_Un_S) && ReadsBannedNumber(ins))
                    {
                        unpaid = (Instruction)ins.Operand;
                        break;
                    }
                }
                // The target must lie inside the trade-good branch and not be a "br": in a single slot the
                // same compare jumps to the "br END" behind the banned branch, which the unpaid test
                // follows at once, and that is not a site.
                if (unpaid == null || list.IndexOf(unpaid) <= from || list.IndexOf(unpaid) >= to || unpaid.OpCode == OpCodes.Br || unpaid.OpCode == OpCodes.Br_S) { continue; }
                var read = unpaid;
                for (int i = 0; i < 8 && read != null && !IsField(read, OpCodes.Ldfld, "ObjectPickup", "isPurchased"); i++) { read = read.Next; }
                if (read == null || !IsField(read, OpCodes.Ldfld, "ObjectPickup", "isPurchased")) { continue; }
                var trade = branch.Next;
                branch.OpCode = OpCodes.Brtrue;
                branch.Operand = trade;
                var call = il.Create(OpCodes.Call, on);
                var skip = il.Create(OpCodes.Brfalse, end);
                var jump = il.Create(OpCodes.Br, unpaid);
                il.InsertAfter(branch, call);
                il.InsertAfter(call, skip);
                il.InsertAfter(skip, jump);
                n++;
            }
            return n;
        }
    }
}
