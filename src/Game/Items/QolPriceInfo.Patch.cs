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
            ["PriceInfoRight"] = 1,
            ["PriceInfoPart"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["PriceInfo"] = PatchPriceInfo(module, refs.Get("QolPriceInfo", "Notepad"), refs.Get("QolPriceInfo", "NotepadRight"), out int right);
            counts["PriceInfoRight"] = right;
            counts["PriceInfoPart"] = PatchPart(module, refs.Get("QolPriceInfo", "NotepadPart"));
        }

        // The price label of a car part or tyre in DragRigidbody.SetEngineCompUI1:
        // "componentTitles[5].text = <sell label> : <objectPickup.sellValue>" becomes
        // "QolPriceInfo.NotepadPart(label, text, objectPickup)".
        internal static int PatchPart(ModuleDefinition module, MethodReference notepadPart)
        {
            var method = FindMethod(module, "DragRigidbody", "SetEngineCompUI1");
            var list = method.Body.Instructions.ToList();
            var il = method.Body.GetILProcessor();
            int count = 0;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].OpCode != OpCodes.Callvirt || !(list[i].Operand is MethodReference set) || set.DeclaringType.Name != "UILabel" || set.Name != "set_text") { continue; }
                for (int j = i - 1; j >= Math.Max(1, i - 6); j--)
                {
                    if (!IsField(list[j], OpCodes.Ldflda, "ObjectPickup", "sellValue")) { continue; }
                    var load = list[j - 1];
                    il.InsertBefore(list[i], load.Operand == null ? il.Create(load.OpCode) : il.Create(load.OpCode, (VariableDefinition)load.Operand));
                    list[i].OpCode = OpCodes.Call;
                    list[i].Operand = notepadPart;
                    count++;
                    break;
                }
            }
            return count;
        }

        // The notepad price labels in DragRigidbody.Update: the two "label.text = <text with
        // pickup.buyValue>" of componentTitles[5] (purchased: sell value and buy value in brackets;
        // in a shop: buy value) become "QolPriceInfo.Notepad(label, text, pickup)", which sets the
        // text itself. The "componentTitles[6].text = string.Empty" that follows them in the same
        // pickup branch becomes "QolPriceInfo.NotepadRight(label, text, pickup)" with the same
        // pickup load (rightCount).
        internal static int PatchPriceInfo(ModuleDefinition module, MethodReference notepad, MethodReference notepadRight, out int rightCount)
        {
            var method = FindMethod(module, "DragRigidbody", "Update");
            var list = method.Body.Instructions.ToList();
            var il = method.Body.GetILProcessor();
            int count = 0;
            rightCount = 0;
            Instruction pickupLoad = null;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].OpCode != OpCodes.Callvirt || !(list[i].Operand is MethodReference set) || set.DeclaringType.Name != "UILabel" || set.Name != "set_text") { continue; }
                for (int j = i - 1; j >= Math.Max(1, i - 6); j--)
                {
                    if (!IsField(list[j], OpCodes.Ldflda, "ObjectPickup", "buyValue")) { continue; }
                    var load = list[j - 1];
                    pickupLoad = load;
                    il.InsertBefore(list[i], load.Operand == null ? il.Create(load.OpCode) : il.Create(load.OpCode, (VariableDefinition)load.Operand));
                    list[i].OpCode = OpCodes.Call;
                    list[i].Operand = notepad;
                    count++;
                    break;
                }
            }
            if (pickupLoad == null) { return count; }
            // The first componentTitles[6] = string.Empty after the last buy site.
            int last = list.FindLastIndex(x => x.OpCode == OpCodes.Call && x.Operand == notepad);
            for (int i = last + 1; i < list.Count; i++)
            {
                if (list[i].OpCode != OpCodes.Callvirt || !(list[i].Operand is MethodReference set) || set.DeclaringType.Name != "UILabel" || set.Name != "set_text") { continue; }
                bool empty = list[i - 1].OpCode == OpCodes.Ldsfld && list[i - 1].Operand is FieldReference f && f.DeclaringType.Name == "String" && f.Name == "Empty";
                bool six = false;
                for (int j = i - 2; j >= Math.Max(0, i - 8); j--) { if (list[j].OpCode == OpCodes.Ldc_I4_6) { six = true; break; } }
                if (!empty || !six) { continue; }
                il.InsertBefore(list[i], pickupLoad.Operand == null ? il.Create(pickupLoad.OpCode) : il.Create(pickupLoad.OpCode, (VariableDefinition)pickupLoad.Operand));
                list[i].OpCode = OpCodes.Call;
                list[i].Operand = notepadRight;
                rightCount = 1;
                break;
            }
            return count;
        }
    }
}
