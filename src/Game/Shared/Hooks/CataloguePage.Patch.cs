using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of CataloguePage: patch sites (game side: Shared/Hooks/CataloguePage.cs).
    internal static class CataloguePagePatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["Laika.SelectExtras"] = 1,
            ["Laika.ExtrasGo"] = 1,
            ["Laika.PaintDecalsGo"] = 1,
            ["Laika.ComponentGo"] = 1,
            ["Laika.SpawnGo"] = 1,
            ["Laika.AddExtra"] = 1,
        };

        internal static void PatchSelect(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["Laika.SelectExtras"] = Postfix(module, "EngineComponentsCataloguePage", "SelectExtras", refs.Get("CataloguePage", "AfterSelectExtras"));
        }

        internal static void PatchGo(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["Laika.ExtrasGo"] = Postfix(module, "EngineComponentsCataloguePage", "ExtrasGo", refs.Get("CataloguePage", "AfterExtrasGo"));
            counts["Laika.PaintDecalsGo"] = Postfix(module, "EngineComponentsCataloguePage", "PaintDecalsGo", refs.Get("CataloguePage", "AfterPaintDecalsGo"));
            // ComponentGo(int) takes the category; the prefix passes only the page (ldarg.0).
            var componentGo = FindMethodByName(module, "EngineComponentsCataloguePage", "ComponentGo");
            var cil = componentGo.Body.GetILProcessor();
            var cfirst = componentGo.Body.Instructions[0];
            cil.InsertBefore(cfirst, cil.Create(OpCodes.Ldarg_0));
            cil.InsertBefore(cfirst, cil.Create(OpCodes.Call, refs.Get("CataloguePage", "BeforeComponentGo")));
            counts["Laika.ComponentGo"] = 1;
            counts["Laika.SpawnGo"] = Postfix(module, "EngineComponentsCataloguePage", "SpawnGo", refs.Get("CataloguePage", "AfterSpawnGo"));
            // "if (QolNoDoubleExtras.Ordered(this, selected)) return;" in AddToShoppingListExtras(int).
            var add = FindMethodByName(module, "EngineComponentsCataloguePage", "AddToShoppingListExtras");
            var ail = add.Body.GetILProcessor();
            var afirst = add.Body.Instructions[0];
            ail.InsertBefore(afirst, ail.Create(OpCodes.Ldarg_0));
            ail.InsertBefore(afirst, ail.Create(OpCodes.Ldarg_1));
            ail.InsertBefore(afirst, ail.Create(OpCodes.Call, refs.Get("QolNoDoubleExtras", "Ordered")));
            ail.InsertBefore(afirst, ail.Create(OpCodes.Brfalse, afirst));
            ail.InsertBefore(afirst, ail.Create(OpCodes.Ret));
            counts["Laika.AddExtra"] = 1;
        }
    }
}
