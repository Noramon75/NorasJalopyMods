using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixOddDigits: patch sites (game side: Items/FixOddDigits.cs).
    internal static class FixOddDigitsPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["OddDigits.Notepad"] = 318,
            ["OddDigits.Prices"] = 24,
        };

        // - DragRigidbody.SetEngineCompUI1 to 5: every Single.ToString() left after Price info,
        //   Durability with decimals, and Fuel with decimals took theirs (this step runs behind them).
        // - Shop and ObjectPickup.SetPriceTag: every "TextMesh.text = ... + \"0\"" or "+ \".00\"". The
        //   pump's two (RefuelLogic) are EcoFuelPrice's.
        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            var number = refs.Get("FixOddDigits", "Number");
            int notepad = 0;
            for (int column = 1; column <= 5; column++) { notepad += Swap(FindMethod(module, "DragRigidbody", "SetEngineCompUI" + column), "System.String System.Single::ToString()", number); }
            counts["OddDigits.Notepad"] = notepad;

            var price = refs.Get("FixOddDigits", "Price");
            int prices = PriceTexts(FindMethod(module, "ObjectPickup", "SetPriceTag"), price);
            var shop = module.GetType("Shop");
            foreach (var method in shop.Methods.Concat(shop.NestedTypes.SelectMany(t => t.NestedTypes.Concat(new[] { t })).SelectMany(t => t.Methods)).Where(m => m.HasBody)) { prices += PriceTexts(method, price); }
            counts["OddDigits.Prices"] = prices;
        }

        static int PriceTexts(MethodDefinition method, MethodReference hook)
        {
            int sites = 0;
            foreach (var ins in method.Body.Instructions)
            {
                if (ins.OpCode != OpCodes.Callvirt || !(ins.Operand is MethodReference m) || m.DeclaringType.Name != "TextMesh" || m.Name != "set_text") { continue; }
                var suffix = ins.Previous?.Previous;
                if (ins.Previous?.OpCode != OpCodes.Call || suffix?.OpCode != OpCodes.Ldstr || !(suffix.Operand is string text) || (text != "0" && text != ".00")) { continue; }
                ins.OpCode = OpCodes.Call;
                ins.Operand = hook;
                sites++;
            }
            return sites;
        }
    }
}
