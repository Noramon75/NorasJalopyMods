using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolPriceInfo: patch sites (game side: Items/QolPriceInfo.cs).
    internal static class QolPriceInfoPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["PriceInfo"] = 2,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["PriceInfo"] = PatchPriceInfo(module, refs.Get("QolPriceInfo", "Notepad"));
        }

        // The notepad price line in DragRigidbody.Update: the two "label.text = <text with
        // pickup.buyValue>" (purchased: sell value and buy value in brackets; in a shop: buy value)
        // become "QolPriceInfo.Notepad(label, text, pickup)", which sets the text itself.
        internal static int PatchPriceInfo(ModuleDefinition module, MethodReference notepad)
        {
            var method = FindMethod(module, "DragRigidbody", "Update");
            var list = method.Body.Instructions.ToList();
            var il = method.Body.GetILProcessor();
            int count = 0;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].OpCode != OpCodes.Callvirt || !(list[i].Operand is MethodReference set) || set.DeclaringType.Name != "UILabel" || set.Name != "set_text") { continue; }
                for (int j = i - 1; j >= Math.Max(1, i - 6); j--)
                {
                    if (!IsField(list[j], OpCodes.Ldflda, "ObjectPickup", "buyValue")) { continue; }
                    var load = list[j - 1];
                    il.InsertBefore(list[i], load.Operand == null ? il.Create(load.OpCode) : il.Create(load.OpCode, (VariableDefinition)load.Operand));
                    list[i].OpCode = OpCodes.Call;
                    list[i].Operand = notepad;
                    count++;
                    break;
                }
            }
            return count;
        }
    }
}
