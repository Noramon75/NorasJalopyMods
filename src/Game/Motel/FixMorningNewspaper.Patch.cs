using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixMorningNewspaper: patch sites (game side: Motel/FixMorningNewspaper.cs).
    internal static class FixMorningNewspaperPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["MorningNewspaperFix"] = 2,
        };

        // - Prefix FixMorningNewspaper.Appears(this) of Newspaper.Start (the coroutine starter).
        // - BedLogic.Trigger (the night's coroutine): mainMenu.WakeUpGeneric(), called once when the
        //   player opens the eyes, goes through FixMorningNewspaper.WakeUp.
        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            int sites = Prefix(module, "Newspaper", "Start", refs.Get("FixMorningNewspaper", "Appears"));
            foreach (var ins in CoroutineMoveNext(module, "BedLogic", "Trigger").Body.Instructions)
            {
                if (ins.OpCode != OpCodes.Callvirt || !(ins.Operand is MethodReference m) || m.DeclaringType.Name != "mainMenu" || m.Name != "WakeUpGeneric") { continue; }
                ins.OpCode = OpCodes.Call;
                ins.Operand = refs.Get("FixMorningNewspaper", "WakeUp");
                sites++;
            }
            counts["MorningNewspaperFix"] = sites;
        }
    }
}
