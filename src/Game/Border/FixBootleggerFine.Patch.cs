using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixBootleggerFine: patch sites (game side: Border/FixBootleggerFine.cs).
    internal static class FixBootleggerFinePatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["BootleggerFineFix"] = 1,
        };

        // In the coroutine BorderLogic.NoSearch, the call of the check reads
        //   ldarg.0; ldfld $self; ldstr "WineAchievementCheck"; callvirt StartCoroutine; pop
        // and gets "ldarg.0; ldfld $self; call Reset" in front of it.
        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            var moveNext = CoroutineMoveNext(module, "BorderLogic", "NoSearch");
            var il = moveNext.Body.GetILProcessor();
            var hook = refs.Get("FixBootleggerFine", "Reset");
            int sites = 0;
            foreach (var ins in moveNext.Body.Instructions.Where(i => i.OpCode == OpCodes.Ldstr && (string)i.Operand == "WineAchievementCheck").ToList())
            {
                var field = ins.Previous;
                var self = field?.Previous;
                if (field == null || field.OpCode != OpCodes.Ldfld || self == null || self.OpCode != OpCodes.Ldarg_0) { continue; }
                il.InsertBefore(self, il.Create(OpCodes.Ldarg_0));
                il.InsertBefore(self, il.Create(OpCodes.Ldfld, (FieldReference)field.Operand));
                il.InsertBefore(self, il.Create(OpCodes.Call, hook));
                sites++;
            }
            counts["BootleggerFineFix"] = sites;
        }
    }
}
