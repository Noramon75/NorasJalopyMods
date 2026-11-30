using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of CheatScrapyardGate: catalog entry and patch sites (game side: World/CheatScrapyardGate.cs).
    internal static class CheatScrapyardGatePatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.ScrapyardGate, Name = "Scrapyard gate always works", Tab = ModTab.Cheats, Category = "World access",
            Description = "Keeps all scrapyard gate parts intact, with just enough fuel and charge to open it once.",
        };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["ScrapyardGate"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // ScrapYard.DefineLockSystem: the broken-part roll Random.Range(0, 8) -> CheatScrapyardGate.GateLock(0, 8, this).
            var lockSystem = FindMethod(module, "ScrapYard", "DefineLockSystem");
            var lil = lockSystem.Body.GetILProcessor();
            int gate = 0;
            foreach (var ins in lockSystem.Body.Instructions.ToList())
            {
                if (IsCall(ins, IntRange) && IsI4(ins.Previous, 8) && IsI4(ins.Previous.Previous, 0))
                {
                    lil.InsertBefore(ins, lil.Create(OpCodes.Ldarg_0));
                    ins.Operand = refs.Get("CheatScrapyardGate", "GateLock");
                    gate++;
                }
            }
            counts["ScrapyardGate"] = gate;
        }
    }
}
