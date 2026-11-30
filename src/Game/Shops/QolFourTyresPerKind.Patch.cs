using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolFourTyresPerKind: catalog entry and patch sites (game side: Shops/QolFourTyresPerKind.cs).
    internal static class QolFourTyresPerKindPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.FourTyresPerKind, Name = "Four tyres per kind", Tab = ModTab.QualityOfLife, Category = "Shops",
            Description = "Every market and petrol station offers 4 road, 4 wet, and 4 off-road tyres, all of one hardness per shop.",
        };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["FourTyresPerKind.Prefix"] = 3,
            ["FourTyresPerKind.Count"] = 3,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Store.Spawn{OnRoad,Wet,OffRoad}Tyres: prefix QolFourTyresPerKind.Tyres(this, kind), and the first
            // Random.Range (the tyre count, before the loop) becomes QolFourTyresPerKind.TyreCount.
            var kinds = new[] { "SpawnOnRoadTyres", "SpawnWetTyres", "SpawnOffRoadTyres" };
            int prefixes = 0, ranges = 0;
            for (int kind = 0; kind < kinds.Length; kind++)
            {
                var spawn = FindMethod(module, "Store", kinds[kind]);
                var il = spawn.Body.GetILProcessor();
                var first = spawn.Body.Instructions[0];
                var range = spawn.Body.Instructions.FirstOrDefault(i => IsCall(i, IntRange)) ?? throw new PatchException($"Store.{kinds[kind]}: no Random.Range.");
                range.Operand = refs.Get("QolFourTyresPerKind", "TyreCount");
                ranges++;
                il.InsertBefore(first, il.Create(OpCodes.Ldarg_0));
                il.InsertBefore(first, il.Create(OpCodes.Ldc_I4, kind));
                il.InsertBefore(first, il.Create(OpCodes.Call, refs.Get("QolFourTyresPerKind", "Tyres")));
                prefixes++;
            }
            counts["FourTyresPerKind.Prefix"] = prefixes;
            counts["FourTyresPerKind.Count"] = ranges;
        }
    }
}
