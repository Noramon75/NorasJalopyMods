using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of CheatIgnoreStolenGoods: catalog entry and patch sites (game side: Border/CheatIgnoreStolenGoods.cs).
    internal static class CheatIgnoreStolenGoodsPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.IgnoreStolenGoods, Name = "Ignore stolen goods", Tab = ModTab.Cheats, Category = "Border",
            Description = "Excludes stolen goods from border searches.",
        };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["IgnoreStolenGoods"] = 6,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // The same searches: "item.isPurchased" (unpaid non-trade item = stolen) through
            // CheatIgnoreStolenGoods.Purchased.
            var purchased = refs.Get("CheatIgnoreStolenGoods", "Purchased");
            int stolen = 0;
            foreach (var name in new[] { "PerformBootSearch", "PerformCrateSearch" })
            {
                var m = FindMethodByName(module, "BorderLogic", name);
                var il = m.Body.GetILProcessor();
                foreach (var ins in m.Body.Instructions.ToList())
                {
                    if (IsField(ins, OpCodes.Ldfld, "ObjectPickup", "isPurchased"))
                    {
                        il.InsertAfter(ins, il.Create(OpCodes.Call, purchased));
                        stolen++;
                    }
                }
            }
            counts["IgnoreStolenGoods"] = stolen;
        }
    }
}
