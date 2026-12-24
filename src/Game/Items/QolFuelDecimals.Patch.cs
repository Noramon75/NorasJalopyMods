using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolFuelDecimals: patch sites (game side: Items/QolFuelDecimals.cs).
    internal static class QolFuelDecimalsPatch
    {
        // Expected number of sites per count key in game 1.0: seven per notepad column (two "x / y",
        // five differences) in five columns, and two in the catalogue.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["FuelDecimals"] = 37,
        };

        // Each "Mathf.Round(litres).ToString()", with a Mathf.Abs between them in the differences: the
        // rounding goes through QolFuelDecimals.Round (same stack), and the Single.ToString() behind
        // it, which takes the address of the stored float, becomes QolFuelDecimals.Text(ref float).
        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            MethodReference round = refs.Get("QolFuelDecimals", "Round"), text = refs.Get("QolFuelDecimals", "Text");
            int sites = PatchMethod(FindMethod(module, "MagazineComponentRelay", "FuelTankSelected"), round, text);
            for (int column = 1; column <= 5; column++) { sites += PatchMethod(FindMethod(module, "DragRigidbody", "SetEngineCompUI" + column), round, text); }
            counts["FuelDecimals"] = sites;
        }

        // The litres are EngineComponent.currentFuelAmount itself or the local that is first set to it
        // (the difference to the fitted tank).
        static int PatchMethod(MethodDefinition method, MethodReference round, MethodReference text)
        {
            var list = method.Body.Instructions.ToList();
            var litres = new HashSet<int>();
            for (int i = 1; i < list.Count; i++)
            {
                int stored = Local(list[i], store: true);
                if (stored >= 0 && IsLitres(list[i - 1])) { litres.Add(stored); }
            }
            int sites = 0;
            for (int i = 1; i < list.Count; i++)
            {
                if (!Calls(list[i], "Mathf", "Round") || !(IsLitres(list[i - 1]) || litres.Contains(Local(list[i - 1], store: false)))) { continue; }
                int print = list.FindIndex(i, x => Calls(x, "Single", "ToString"));
                if (print < 0 || print - i > 4) { throw new PatchException("Fuel with decimals: unexpected code in " + method.DeclaringType.Name + "." + method.Name + "."); }
                list[i].Operand = round;
                list[print].Operand = text;
                sites++;
            }
            return sites;
        }

        static bool IsLitres(Instruction i) => IsField(i, OpCodes.Ldfld, "EngineComponent", "currentFuelAmount");

        static bool Calls(Instruction i, string type, string name) =>
            i.OpCode == OpCodes.Call && i.Operand is MethodReference m && m.DeclaringType.Name == type && m.Name == name && m.Parameters.Count == (name == "Round" ? 1 : 0);

        // The index of the local an instruction loads or stores, else -1.
        static int Local(Instruction i, bool store)
        {
            OpCode[] small = store
                ? new[] { OpCodes.Stloc_0, OpCodes.Stloc_1, OpCodes.Stloc_2, OpCodes.Stloc_3 }
                : new[] { OpCodes.Ldloc_0, OpCodes.Ldloc_1, OpCodes.Ldloc_2, OpCodes.Ldloc_3 };
            int index = System.Array.IndexOf(small, i.OpCode);
            if (index >= 0) { return index; }
            bool named = store ? i.OpCode == OpCodes.Stloc_S || i.OpCode == OpCodes.Stloc : i.OpCode == OpCodes.Ldloc_S || i.OpCode == OpCodes.Ldloc;
            return named && i.Operand is VariableDefinition v ? v.Index : -1;
        }
    }
}
