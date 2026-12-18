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
        }
    }
}
