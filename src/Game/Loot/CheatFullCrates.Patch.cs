using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of CheatFullCrates: patch sites (game side: Loot/CheatFullCrates.cs).
    internal static class CheatFullCratesPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["FullCrates"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // BoxContents.SpawnContents: Random.Range(0, slots.Length) -> CheatFullCrates.ItemCount; the
            // method's other two rolls are Random.Range(0, 100) and stay.
            int n = 0;
            foreach (var ins in FindMethod(module, "BoxContents", "SpawnContents").Body.Instructions)
            {
                if (IsCall(ins, IntRange) && !IsI4(ins.Previous, 100)) { ins.Operand = refs.Get("CheatFullCrates", "ItemCount"); n++; }
            }
            counts["FullCrates"] = n;
        }
    }
}
