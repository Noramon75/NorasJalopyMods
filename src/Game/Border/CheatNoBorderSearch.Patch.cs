using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of CheatNoBorderSearch: catalog entry and patch sites (game side: Border/CheatNoBorderSearch.cs).
    internal static class CheatNoBorderSearchPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.NoBorderSearch, Name = "No border search", Tab = ModTab.Cheats, Category = "Border",
            Description = "Makes the border guard let you through without searching the car.",
        };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["NoBorderSearch"] = 6,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["NoBorderSearch"] = PatchBorderSearch(module, refs.Get("CheatNoBorderSearch", "Guard"));
        }

        // BorderLogic.ReadThroughPapers starts the guard with StartCoroutine("GuardToBoot"); the name
        // goes through CheatNoBorderSearch.Guard, which returns "NoSearch" when the mod is on.
        internal static int PatchBorderSearch(ModuleDefinition module, MethodReference guard)
        {
            var moveNext = CoroutineMoveNext(module, "BorderLogic", "ReadThroughPapers");
            var il = moveNext.Body.GetILProcessor();
            var sites = moveNext.Body.Instructions.Where(i => i.OpCode == OpCodes.Ldstr && (string)i.Operand == "GuardToBoot").ToList();
            foreach (var ins in sites) { il.InsertAfter(ins, il.Create(OpCodes.Call, guard)); }
            return sites.Count;
        }
    }
}
