using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixUnpaidGoods: patch sites (game side: Shops/FixUnpaidGoods.cs).
    internal static class FixUnpaidGoodsPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["UnpaidGoodsFix"] = 7,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            var hook = refs.Get("FixUnpaidGoods", "Remove");
            // ObjectPickup.ReturnToShelf: "ldc.i4.0; callvirt List<GameObject>.RemoveAt(int)" on
            // unPaidCatalogue gets the good "ldarg.0" and calls the hook instead.
            int sites = Replace(FindMethod(module, "ObjectPickup", "ReturnToShelf"), hook, null);
            // Shop.Trigger and Shop.BulkTransaction (coroutines): the same call; the good is the
            // field the following "currentlyProcessedObject = field" stores.
            sites += Replace(CoroutineMoveNext(module, "Shop", "Trigger"), hook, "Shop");
            sites += Replace(CoroutineMoveNext(module, "Shop", "BulkTransaction"), hook, "Shop");
            counts["UnpaidGoodsFix"] = sites;
        }

        static int Replace(MethodDefinition method, MethodReference hook, string storeOwner)
        {
            var il = method.Body.GetILProcessor();
            int sites = 0;
            foreach (var ins in method.Body.Instructions.ToList())
            {
                if (ins.OpCode != OpCodes.Callvirt || !(ins.Operand is MethodReference m) || m.Name != "RemoveAt" || m.DeclaringType.Name != "List`1") { continue; }
                if (ins.Previous == null || !IsI4(ins.Previous, 0) || !ListIsUnpaid(ins)) { continue; }
                if (storeOwner == null)
                {
                    il.InsertBefore(ins, il.Create(OpCodes.Ldarg_0));
                }
                else
                {
                    // The held good: the "ldfld" in front of the next "stfld Shop::currentlyProcessedObject".
                    var store = ins.Next;
                    while (store != null && !IsField(store, OpCodes.Stfld, storeOwner, "currentlyProcessedObject")) { store = store.Next; }
                    if (store == null || store.Previous.OpCode != OpCodes.Ldfld) { throw new PatchException("Shop: the good of the unpaid list's RemoveAt not found."); }
                    il.InsertBefore(ins, il.Create(OpCodes.Ldarg_0));
                    il.InsertBefore(ins, il.Create(OpCodes.Ldfld, (FieldReference)store.Previous.Operand));
                }
                ins.OpCode = OpCodes.Call;
                ins.Operand = hook;
                sites++;
            }
            return sites;
        }

        // The list the call works on is Store.unPaidCatalogue: its ldfld stands a few instructions earlier.
        static bool ListIsUnpaid(Instruction call)
        {
            var at = call.Previous;
            for (int i = 0; i < 12 && at != null; i++, at = at.Previous)
            {
                if (IsField(at, OpCodes.Ldfld, "Store", "unPaidCatalogue")) { return true; }
            }
            return false;
        }
    }
}
