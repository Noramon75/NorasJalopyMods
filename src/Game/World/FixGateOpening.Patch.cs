using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixGateOpening: patch sites (game side: World/FixGateOpening.cs).
    internal static class FixGateOpeningPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["GateOpeningFix"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Prefix "if (FixGateOpening.Keep(this, col)) return;" in ShopGate.OnCollisionEnter(Collision).
            var type = module.GetType("ShopGate") ?? throw new PatchException("Type ShopGate not found.");
            var target = type.Methods.SingleOrDefault(m => m.Name == "OnCollisionEnter" && m.Parameters.Count == 1 && m.HasBody && m.ReturnType.MetadataType == MetadataType.Void)
                ?? throw new PatchException("Method ShopGate.OnCollisionEnter not found.");
            var il = target.Body.GetILProcessor();
            var first = target.Body.Instructions[0];
            il.InsertBefore(first, il.Create(OpCodes.Ldarg_0));
            il.InsertBefore(first, il.Create(OpCodes.Ldarg_1));
            il.InsertBefore(first, il.Create(OpCodes.Call, refs.Get("FixGateOpening", "Keep")));
            il.InsertBefore(first, il.Create(OpCodes.Brfalse, first));
            il.InsertBefore(first, il.Create(OpCodes.Ret));
            counts["GateOpeningFix"] = 1;
        }
    }
}
