using System;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // Patch sites the shop stock switches share (docs/game/shops.md#shop-stock).
    internal static class HelperShopStockPatch
    {
        internal const string FloatRange = "System.Single UnityEngine.Random::Range(System.Single,System.Single)";

        // Store.<method>: the first Random.Range(int, int), the count roll before the spawn loop (the
        // loop's own rolls pick a prefab and a place), becomes <type>.Count(min, max, this). The store
        // is pushed right before the call, after the roll's two arguments; no branch targets the call.
        internal static int CountRoll(ModuleDefinition module, ModReferences refs, string method, string type)
        {
            var spawn = FindMethod(module, "Store", method);
            var range = spawn.Body.Instructions.FirstOrDefault(i => IsCall(i, IntRange)) ?? throw new PatchException($"Store.{method}: no Random.Range.");
            var il = spawn.Body.GetILProcessor();
            il.InsertBefore(range, il.Create(OpCodes.Ldarg_0));
            range.Operand = refs.Get(type, "Count");
            return 1;
        }

        // Store.SpawnSupplies: every Random.Range(float, float), the count roll of one trade good
        // ((int)Random.Range(0f, places * share), share by the good's state), becomes
        // <type>.Count(min, max, this, good). The good (0..5) is that of the nearest supplySpawnLocs1..6
        // read before the roll. Returns the number of rolls replaced.
        internal static int SupplyRolls(ModuleDefinition module, ModReferences refs, string type)
        {
            var spawn = FindMethod(module, "Store", "SpawnSupplies");
            var il = spawn.Body.GetILProcessor();
            var hook = refs.Get(type, "Count");
            int replaced = 0;
            foreach (var range in spawn.Body.Instructions.Where(i => IsCall(i, FloatRange)).ToList())
            {
                int good = -1;
                for (var p = range.Previous; p != null && good < 0; p = p.Previous)
                {
                    if (p.OpCode == OpCodes.Ldfld && p.Operand is FieldReference f && f.Name.StartsWith("supplySpawnLocs", StringComparison.Ordinal)
                        && int.TryParse(f.Name.Substring("supplySpawnLocs".Length), out int n) && n >= 1 && n <= 6)
                    {
                        good = n - 1;
                    }
                }
                if (good < 0) { throw new PatchException("Store.SpawnSupplies: a count roll without a supplySpawnLocs field before it."); }
                il.InsertBefore(range, il.Create(OpCodes.Ldarg_0));
                il.InsertBefore(range, il.Create(OpCodes.Ldc_I4, good));
                range.Operand = hook;
                replaced++;
            }
            return replaced;
        }
    }
}
