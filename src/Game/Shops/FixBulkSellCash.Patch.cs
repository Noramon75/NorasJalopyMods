using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixBulkSellCash: patch sites (game side: Shops/FixBulkSellCash.cs).
    internal static class FixBulkSellCashPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["BulkSellCashFix"] = 4,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Shop.BulkTransaction (coroutine). Each slot group tests "good.sellValue == 0" (a read of
            // the field, or of CheatShopsBuyEverything's hook when that mod's step ran before) and jumps over the
            // "not sellable" answer to the selling code. The single-slot group's selling code starts with
            // the cash check (it stores calcShopLiquidity); the four others do not: in front of their
            // selling code "this.$self; this.$objN; call FixBulkSellCash.Short; brfalse selling; br end"
            // is inserted, "end" being where the game's own "insufficient funds" branch of the first
            // group goes.
            var method = CoroutineMoveNext(module, "Shop", "BulkTransaction");
            var il = method.Body.GetILProcessor();
            var hook = refs.Get("FixBulkSellCash", "Short");
            var self = method.DeclaringType.Fields.Single(f => f.Name.StartsWith("$self_", System.StringComparison.Ordinal));
            var ready = method.Body.Instructions.First(i => IsField(i, OpCodes.Stfld, "Shop", "ready"));
            if (ready.Next == null || ready.Next.OpCode != OpCodes.Br) { throw new PatchException("Shop.BulkTransaction: end of the transaction step not found."); }
            var end = (Instruction)ready.Next.Operand;
            int sites = 0;
            foreach (var test in method.Body.Instructions.Where(i => i.OpCode == OpCodes.Bne_Un && i.Operand is Instruction).ToList())
            {
                var sell = (Instruction)test.Operand;
                if (!IsI4(test.Previous?.Previous, 0) || !ReadsSellValue(test.Previous.Previous.Previous)) { continue; }
                if (HasCashCheck(sell)) { continue; }
                var good = GoodField(test);
                var first = il.Create(OpCodes.Ldarg_0);
                il.InsertBefore(sell, first);
                il.InsertBefore(sell, il.Create(OpCodes.Ldfld, self));
                il.InsertBefore(sell, il.Create(OpCodes.Ldarg_0));
                il.InsertBefore(sell, il.Create(OpCodes.Ldfld, good));
                il.InsertBefore(sell, il.Create(OpCodes.Call, hook));
                il.InsertBefore(sell, il.Create(OpCodes.Brfalse, sell));
                il.InsertBefore(sell, il.Create(OpCodes.Br, end));
                test.Operand = first;
                sites++;
            }
            counts["BulkSellCashFix"] = sites;
        }

        // "ldfld ObjectPickup::sellValue", or "call CheatShopsBuyEverything::SellValue" once that mod's step has run.
        static bool ReadsSellValue(Instruction ins) =>
            ins != null && (IsField(ins, OpCodes.Ldfld, "ObjectPickup", "sellValue")
                || (ins.OpCode == OpCodes.Call && ins.Operand is MethodReference m && m.DeclaringType.Name == "CheatShopsBuyEverything" && m.Name == "SellValue"));

        // The selling code of the first group begins with the liquidity check: it stores calcShopLiquidity soon.
        static bool HasCashCheck(Instruction sell)
        {
            var at = sell;
            for (int i = 0; i < 20 && at != null; i++, at = at.Next)
            {
                if (at.OpCode == OpCodes.Stfld && at.Operand is FieldReference f && f.Name.StartsWith("$calcShopLiquidity", System.StringComparison.Ordinal)) { return true; }
            }
            return false;
        }

        // The field of the good the test reads: "ldarg.0; ldfld $objN; ldtoken ObjectPickup; ...; ldfld sellValue".
        static FieldReference GoodField(Instruction test)
        {
            var at = test.Previous;
            for (int i = 0; i < 10 && at != null; i++, at = at.Previous)
            {
                if (at.OpCode == OpCodes.Ldfld && at.Operand is FieldReference f && f.FieldType.Name == "GameObject") { return f; }
            }
            throw new PatchException("Shop.BulkTransaction: the good of the sell test not found.");
        }
    }
}
