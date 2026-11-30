using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolLaikaMorePaints: catalog entry and patch sites (game side: LaikaDealer/QolLaikaMorePaints.cs).
    internal static class QolLaikaMorePaintsPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.LaikaMorePaints, Name = "More paints and decals", Tab = ModTab.QualityOfLife, Category = "Laika shop",
            Description = "Every Laika shop offers 2 paints, 2 pearl paints, and 3 decals.",
            Help = "The paints and decals page of the Laika catalogue shows 7 offers instead of 4, always in this order:\n\nSlots 1-2\tpaints: colour the part you spray\nSlots 3-4\tpearl paints: change only the shine of the part, its colour stays\nSlots 5-7\tdecals: stickers for the car\n\nThe offers are drawn at random from all paints and decals of the game.",
        };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["Laika.SelectPaintDecals"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["Laika.SelectPaintDecals"] = Postfix(module, "EngineComponentsCataloguePage", "SelectPaintDecals", refs.Get("QolLaikaMorePaints", "AfterSelectPaintDecals"));
        }
    }
}
