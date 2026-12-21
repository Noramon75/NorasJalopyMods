using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolShopTyres: patch sites (game side: Shops/QolShopTyres.cs).
    internal static class QolShopTyresPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["ShopTyres.Prefix"] = 3,
            ["ShopTyres.Count"] = 3,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Store.Spawn{OnRoad,Wet,OffRoad}Tyres: prefix QolShopTyres.Tyres(this, kind), and the first
            // Random.Range (the tyre count, before the loop) becomes QolShopTyres.TyreCount(min, max, this).
            var kinds = new[] { "SpawnOnRoadTyres", "SpawnWetTyres", "SpawnOffRoadTyres" };
            int prefixes = 0, ranges = 0;
            for (int kind = 0; kind < kinds.Length; kind++)
            {
                var spawn = FindMethod(module, "Store", kinds[kind]);
                var il = spawn.Body.GetILProcessor();
                var first = spawn.Body.Instructions[0];
                var range = spawn.Body.Instructions.FirstOrDefault(i => IsCall(i, IntRange)) ?? throw new PatchException($"Store.{kinds[kind]}: no Random.Range.");
                il.InsertBefore(range, il.Create(OpCodes.Ldarg_0));   // the store, after the roll's two arguments
                range.Operand = refs.Get("QolShopTyres", "TyreCount");
                ranges++;
                il.InsertBefore(first, il.Create(OpCodes.Ldarg_0));
                il.InsertBefore(first, il.Create(OpCodes.Ldc_I4, kind));
                il.InsertBefore(first, il.Create(OpCodes.Call, refs.Get("QolShopTyres", "Tyres")));
                prefixes++;
            }
            counts["ShopTyres.Prefix"] = prefixes;
            counts["ShopTyres.Count"] = ranges;
        }
    }
}
