using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of CheatSuperCleaner: catalog entry and patch sites (game side: Items/CheatSuperCleaner.cs).
    internal static class CheatSuperCleanerPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.SuperCleaner, Name = "Super cleaner", Tab = ModTab.Cheats, Category = "Cleaning",
            Description = "Completely cleans a part with one wipe.",
        };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["SuperCleaner"] = 20,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Director.<Part>DirtDown: "alpha - 0.33" goes through CheatSuperCleaner.Alpha.
            var alpha = refs.Get("CheatSuperCleaner", "Alpha");
            int cleaner = 0;
            foreach (var m in module.GetType("Director").Methods.Where(m => m.HasBody && m.Name.EndsWith("DirtDown", StringComparison.Ordinal)))
            {
                var il = m.Body.GetILProcessor();
                var list = m.Body.Instructions.ToList();
                for (int i = 0; i < list.Count - 1; i++)
                {
                    if (list[i].OpCode == OpCodes.Ldc_R4 && (float)list[i].Operand == 0.33f && list[i + 1].OpCode == OpCodes.Sub)
                    {
                        il.InsertAfter(list[i + 1], il.Create(OpCodes.Call, alpha));
                        cleaner++;
                    }
                }
            }
            counts["SuperCleaner"] = cleaner;
        }
    }
}
