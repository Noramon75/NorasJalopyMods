using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of BigBorderAlwaysSearch: patch sites (game side: Border/BigBorderAlwaysSearch.cs).
    internal static class BigBorderAlwaysSearchPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["BorderAlwaysSearch.Roll"] = 3,
            ["BorderAlwaysSearch.Arrived"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // The ReadThroughPapers coroutine: each "NoSearch" passed to StartCoroutine (one per
            // driving fine tier) goes through BigBorderAlwaysSearch.Coroutine (string in, string out).
            var moveNext = CoroutineMoveNext(module, "BorderLogic", "ReadThroughPapers");
            var il = moveNext.Body.GetILProcessor();
            var coroutine = refs.Get("BigBorderAlwaysSearch", "Coroutine");
            var sites = moveNext.Body.Instructions.Where(i => i.OpCode == OpCodes.Ldstr && (string)i.Operand == "NoSearch").ToList();
            foreach (var ins in sites) { il.InsertAfter(ins, il.Create(OpCodes.Call, coroutine)); }
            counts["BorderAlwaysSearch.Roll"] = sites.Count;
            // Prefix BigBorderAlwaysSearch.Arrived(this) in BorderLogic.GuardArrivedAtBoot.
            counts["BorderAlwaysSearch.Arrived"] = Prefix(module, "BorderLogic", "GuardArrivedAtBoot", refs.Get("BigBorderAlwaysSearch", "Arrived"));
        }
    }
}
