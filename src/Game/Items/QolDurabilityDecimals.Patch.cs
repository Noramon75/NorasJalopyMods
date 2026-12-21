using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolDurabilityDecimals: patch sites (game side: Items/QolDurabilityDecimals.cs).
    internal static class QolDurabilityDecimalsPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["DurabilityDecimals"] = 2,
            ["DurabilityKitLine"] = 1,
        };

        // DragRigidbody.SetEngineCompUI1, the label text built after the key ui_pickup_21:
        //   Language.Get("ui_pickup_21") + " : " + Mathf.Round(condition).ToString() + "/" + ...
        // The first Mathf.Round after the ldstr goes through QolDurabilityDecimals.Round (same
        // stack), and the first Single.ToString() after it, which takes the address of the stored
        // float, becomes the static QolDurabilityDecimals.Text(ref float).
        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            var list = FindMethod(module, "DragRigidbody", "SetEngineCompUI1").Body.Instructions.ToList();
            int start = list.FindIndex(i => i.OpCode == OpCodes.Ldstr && i.Operand is string s && s == "ui_pickup_21");
            int round = start < 0 ? -1 : list.FindIndex(start, i => i.OpCode == OpCodes.Call && i.Operand is MethodReference m && m.DeclaringType.Name == "Mathf" && m.Name == "Round");
            int text = round < 0 ? -1 : list.FindIndex(round, i => i.OpCode == OpCodes.Call && i.Operand is MethodReference m && m.DeclaringType.Name == "Single" && m.Name == "ToString" && !m.HasParameters);
            int stop = start < 0 ? -1 : list.FindIndex(start, i => i.OpCode == OpCodes.Callvirt && i.Operand is MethodReference m && m.Name == "set_text");
            if (start < 0 || round < 0 || text < 0 || text > stop) { throw new PatchException("Durability with decimals: unexpected code in DragRigidbody.SetEngineCompUI1."); }
            list[round].Operand = refs.Get("QolDurabilityDecimals", "Round");
            list[text].Operand = refs.Get("QolDurabilityDecimals", "Text");
            counts["DurabilityDecimals"] = 2;
            counts["DurabilityKitLine"] = PatchKitLine(module, refs.Get("QolDurabilityDecimals", "KitLine"));
        }

        // DragRigidbody.Update, the notepad of a pickup (a repair kit is one): the game empties the
        // unused label componentTitles[8] with "label.text = string.Empty" after the price labels.
        // That call becomes "QolDurabilityDecimals.KitLine(label, text, pickup)", which sets the
        // text itself and adds the kit's remaining-budget line. The pickup is the local the first
        // "pickup.buyValue" of the branch reads.
        internal static int PatchKitLine(ModuleDefinition module, MethodReference kitLine)
        {
            var method = FindMethod(module, "DragRigidbody", "Update");
            var list = method.Body.Instructions.ToList();
            var il = method.Body.GetILProcessor();
            int buy = list.FindIndex(i => IsField(i, OpCodes.Ldflda, "ObjectPickup", "buyValue"));
            if (buy < 1) { throw new PatchException("Durability with decimals: unexpected code in DragRigidbody.Update."); }
            var pickupLoad = list[buy - 1];
            for (int i = buy + 1; i < list.Count; i++)
            {
                if (list[i].OpCode != OpCodes.Callvirt || !(list[i].Operand is MethodReference set) || set.DeclaringType.Name != "UILabel" || set.Name != "set_text") { continue; }
                bool empty = list[i - 1].OpCode == OpCodes.Ldsfld && list[i - 1].Operand is FieldReference f && f.DeclaringType.Name == "String" && f.Name == "Empty";
                bool eight = false;
                for (int j = i - 2; j >= Math.Max(0, i - 8); j--) { if (list[j].OpCode == OpCodes.Ldc_I4_8) { eight = true; break; } }
                if (!empty || !eight) { continue; }
                il.InsertBefore(list[i], pickupLoad.Operand == null ? il.Create(pickupLoad.OpCode) : il.Create(pickupLoad.OpCode, (VariableDefinition)pickupLoad.Operand));
                list[i].OpCode = OpCodes.Call;
                list[i].Operand = kitLine;
                return 1;
            }
            throw new PatchException("Durability with decimals: the notepad label is missing in DragRigidbody.Update.");
        }
    }
}
