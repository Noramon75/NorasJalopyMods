using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of CheatNoKarma: catalog entry and patch sites (game side: World/CheatNoKarma.cs).
    internal static class CheatNoKarmaPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.NoKarma, Name = "Stolen goods stay", Tab = ModTab.Cheats, Category = "Border",
            Description = "Unpaid goods in the boot and on the roof are never swapped for junk overnight.",
            Achievements = "Prevents: Garbage Cannot (experienced karma).",
        };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["NoKarma"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // mainMenu.SaveInventory: "this.SavingStolenGoods()" (the karma roll) -> CheatNoKarma.SavingStolenGoods(this).
            counts["NoKarma"] = ReplaceCall(FindMethod(module, "mainMenu", "SaveInventory"), "mainMenu", "SavingStolenGoods", refs.Get("CheatNoKarma", "SavingStolenGoods"));
        }
    }
}
