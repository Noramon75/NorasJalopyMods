using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of EcoPartPrices: patch sites (game side: Economy/EcoPartPrices.cs).
    internal static class EcoPartPricesPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["PartPrices.Page"] = 40,
            ["PartPrices.Relay"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["PartPrices.Page"] = Swap(module, "EngineComponentsCataloguePage", refs.Get("EcoPartPrices", "Price"));
            counts["PartPrices.Relay"] = Swap(module, "CataloguePagePurchaseRelay", refs.Get("EcoPartPrices", "RelayPrice"));
        }

        // Every read of ObjectPickup.buyValue in the instance methods of the type (its coroutine
        // types read none) goes through the hook with the item and "this": "ldfld" becomes
        // "ldarg.0; call hook". "ldflda" (for buyValue.ToString()) becomes "ldarg.0; call hook;
        // stloc tmp; ldloca tmp", so the call still has an address; one new local per method.
        static int Swap(ModuleDefinition module, string type, MethodReference hook)
        {
            var t = module.GetType(type) ?? throw new PatchException($"Type {type} not found.");
            if (t.NestedTypes.SelectMany(n => n.NestedTypes).SelectMany(n => n.Methods).Where(m => m.HasBody)
                .Any(m => m.Body.Instructions.Any(i => IsBuyValue(i, OpCodes.Ldfld) || IsBuyValue(i, OpCodes.Ldflda))))
            {
                throw new PatchException($"{type}: a coroutine reads buyValue.");
            }
            int n = 0;
            foreach (var m in t.Methods.Where(m => m.HasBody && !m.IsStatic))
            {
                var il = m.Body.GetILProcessor();
                VariableDefinition temp = null;
                foreach (var ins in m.Body.Instructions.ToList())
                {
                    bool address = IsBuyValue(ins, OpCodes.Ldflda);
                    if (!address && !IsBuyValue(ins, OpCodes.Ldfld)) { continue; }
                    ins.OpCode = OpCodes.Ldarg_0;
                    ins.Operand = null;
                    var call = il.Create(OpCodes.Call, hook);
                    il.InsertAfter(ins, call);
                    if (address)
                    {
                        if (temp == null) { temp = new VariableDefinition(module.TypeSystem.Single); m.Body.Variables.Add(temp); }
                        var store = il.Create(OpCodes.Stloc, temp);
                        il.InsertAfter(call, store);
                        il.InsertAfter(store, il.Create(OpCodes.Ldloca, temp));
                    }
                    n++;
                }
            }
            return n;
        }

        static bool IsBuyValue(Instruction ins, OpCode op) => IsField(ins, op, "ObjectPickup", "buyValue");
    }
}
