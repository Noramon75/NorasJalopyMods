using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of CheatScrapyardParts: catalog entry and patch sites (game side: Loot/CheatScrapyardParts.cs).
    internal static class CheatScrapyardPartsPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.ScrapyardParts, Name = "Scrapyard parts", Tab = ModTab.Cheats, Category = "Parts",
            Description = "Controls how many scrapyard shelf slots hold a part.",
            Options =
            {
                new ModOption("game", "game", 0, SwitchTone.Off),
                new ModOption("half", "half of the slots", 1, SwitchTone.Partial),
                new ModOption("all", "all slots", 2, SwitchTone.On),
            }
        };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["ScrapyardParts"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // ScrapYard.SpawnJunk: the part count Random.Range(2, 4) -> CheatScrapyardParts.ScrapCount(2, 4, this).
            var junk = FindMethod(module, "ScrapYard", "SpawnJunk");
            var jil = junk.Body.GetILProcessor();
            int scrap = 0;
            foreach (var ins in junk.Body.Instructions.ToList())
            {
                if (IsCall(ins, IntRange) && IsI4(ins.Previous, 4) && IsI4(ins.Previous.Previous, 2))
                {
                    jil.InsertBefore(ins, jil.Create(OpCodes.Ldarg_0));
                    ins.Operand = refs.Get("CheatScrapyardParts", "ScrapCount");
                    scrap++;
                }
            }
            counts["ScrapyardParts"] = scrap;
        }
    }
}
