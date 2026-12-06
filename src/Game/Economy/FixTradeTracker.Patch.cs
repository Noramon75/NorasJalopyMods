using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixTradeTracker: patch sites (game side: Economy/FixTradeTracker.cs).
    internal static class FixTradeTrackerPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["TradeTrackerFix"] = 5,
        };

        // Shop.CheckAchievements: after the test "_steam != null" (ldfld _steam; ldnull; call
        // op_Inequality) every store into a Director.*GoodTracker reads
        //   ... ldfld tracker; conv.r4; ldloc amount; add; conv.i4; stfld tracker
        // and its "add" becomes "call FixTradeTracker.Add" (same stack: two floats in, one out).
        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            var method = FindMethod(module, "Shop", "CheckAchievements");
            var list = method.Body.Instructions;
            var test = list.FirstOrDefault(i => i.OpCode == OpCodes.Call && i.Operand is MethodReference m && m.Name == "op_Inequality"
                && i.Previous?.OpCode == OpCodes.Ldnull && IsField(i.Previous.Previous, OpCodes.Ldfld, "Shop", "_steam"));
            if (test == null) { throw new PatchException("Shop.CheckAchievements: the Steam test was not found."); }
            var hook = refs.Get("FixTradeTracker", "Add");
            int sites = 0;
            for (var ins = test.Next; ins != null; ins = ins.Next)
            {
                if (ins.OpCode != OpCodes.Stfld || !(ins.Operand is FieldReference f) || f.DeclaringType.Name != "Director" || !f.Name.EndsWith("GoodTracker")) { continue; }
                var add = ins.Previous?.Previous;
                if (ins.Previous?.OpCode != OpCodes.Conv_I4 || add == null || add.OpCode != OpCodes.Add) { throw new PatchException("Shop.CheckAchievements: unexpected tracker update."); }
                add.OpCode = OpCodes.Call;
                add.Operand = hook;
                sites++;
            }
            counts["TradeTrackerFix"] = sites;
        }
    }
}
