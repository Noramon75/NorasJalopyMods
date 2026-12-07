using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of EcoFuelPrice: patch sites (game side: Economy/EcoFuelPrice.cs).
    internal static class EcoFuelPricePatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["FuelPrice.Litre"] = 2,
            ["FuelPrice.Till"] = 2,
            ["FuelPrice.Limit"] = 2,
            ["FuelPrice.Wheels"] = 1,
            ["FuelPrice.Log"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // RefuelLogic.Update has two branches (petrol can, car tank) with the same sites.
            var update = FindMethod(module, "RefuelLogic", "Update");
            var il = update.Body.GetILProcessor();
            var litre = refs.Get("EcoFuelPrice", "Litre");
            var till = refs.Get("EcoFuelPrice", "TillText");
            var limit = refs.Get("EcoFuelPrice", "Limit");
            int litres = 0, tills = 0, limits = 0;
            foreach (var ins in update.Body.Instructions.ToList())
            {
                // "shop.totalPrice + 1": "ldc.i4.1" becomes "ldarg.0; call Litre(pump)"; the
                // game's conv.r4 follows.
                if (ins.OpCode == OpCodes.Ldc_I4_1 && ins.Previous != null && IsField(ins.Previous, OpCodes.Ldfld, "Shop", "totalPrice")
                    && ins.Next != null && ins.Next.OpCode == OpCodes.Conv_R4 && ins.Next.Next != null && ins.Next.Next.OpCode == OpCodes.Add)
                {
                    ins.OpCode = OpCodes.Ldarg_0;
                    ins.Operand = null;
                    il.InsertAfter(ins, il.Create(OpCodes.Call, litre));
                    litres++;
                }
                // "text = totalPrice.ToString() + \".00\"": the setter becomes "ldarg.0; call
                // TillText(text, value, pump)".
                else if (ins.OpCode == OpCodes.Callvirt && ins.Operand is MethodReference m && m.DeclaringType.Name == "TextMesh" && m.Name == "set_text"
                    && ins.Previous != null && ins.Previous.Previous != null && ins.Previous.Previous.OpCode == OpCodes.Ldstr && (string)ins.Previous.Previous.Operand == ".00")
                {
                    ins.OpCode = OpCodes.Ldarg_0;
                    ins.Operand = null;
                    il.InsertAfter(ins, il.Create(OpCodes.Call, till));
                    tills++;
                }
                // "fuelWatcher == (float)director.totalWealth": the conv.r4 becomes "ldarg.0;
                // call Limit(wealth, pump)".
                else if (ins.OpCode == OpCodes.Conv_R4 && ins.Previous != null && IsField(ins.Previous, OpCodes.Ldfld, "Director", "totalWealth"))
                {
                    ins.OpCode = OpCodes.Ldarg_0;
                    ins.Operand = null;
                    il.InsertAfter(ins, il.Create(OpCodes.Call, limit));
                    limits++;
                }
            }
            counts["FuelPrice.Litre"] = litres;
            counts["FuelPrice.Till"] = tills;
            counts["FuelPrice.Limit"] = limits;

            // "if (EcoFuelPrice.Wheels(this)) return;" at the start of RefuelLogic.FuelPriceUpdate.
            counts["FuelPrice.Wheels"] = SkipPrefix(module, "RefuelLogic", "FuelPriceUpdate", refs.Get("EcoFuelPrice", "Wheels"));

            // Shop.fuelPrice, read only for the event log's line in the Payed coroutine.
            counts["FuelPrice.Log"] = SwapFloatField(module, "Shop", "Shop", "fuelPrice", refs.Get("EcoFuelPrice", "LogPrice"), null);
        }
    }
}
