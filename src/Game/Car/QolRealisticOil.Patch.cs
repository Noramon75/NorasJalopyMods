using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolRealisticOil: patch sites (game side: Car/QolRealisticOil.cs).
    internal static class QolRealisticOilPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["RealisticOil.FuelEconomy"] = 1,
            ["RealisticOil.TopSpeed"] = 1,
            ["RealisticOil.Acceleration"] = 1,
            // The rich mix's engine pitch: two blocks in CarLogic, two in IgnitionLogic's coroutines.
            ["RealisticOil.RichPitch"] = 4,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Postfixes on the three CarPerformance methods that apply the oil mix.
            counts["RealisticOil.FuelEconomy"] = Postfix(module, "CarPerformance", "UpdateFuelEconomy", refs.Get("QolRealisticOil", "AfterFuelEconomy"));
            counts["RealisticOil.TopSpeed"] = Postfix(module, "CarPerformance", "UpdatePerformanceTopSpeed", refs.Get("QolRealisticOil", "AfterTopSpeed"));
            counts["RealisticOil.Acceleration"] = Postfix(module, "CarPerformance", "UpdatePerformanceAcceleration", refs.Get("QolRealisticOil", "AfterAcceleration"));

            // The engine's pitch by mix (CarLogic, IgnitionLogic): each block compares the tank's
            // fuelMix with 0, 1, 2, and again 2, where the game meant 3 (rich, pitch / 1.1), so rich
            // sounds like optimal. The constant of every second "fuelMix == 2" in a method goes
            // through QolRealisticOil.RichMix, which gives 3 while the mod is on.
            var hook = refs.Get("QolRealisticOil", "RichMix");
            int pitch = 0;
            foreach (var type in module.Types.Where(t => t.Name == "CarLogic" || t.Name == "IgnitionLogic").SelectMany(AndNested))
            {
                foreach (var method in type.Methods.Where(m => m.HasBody))
                {
                    var il = method.Body.GetILProcessor();
                    int twos = 0;
                    foreach (var ins in method.Body.Instructions.ToList())
                    {
                        if (ins.OpCode != OpCodes.Ldfld || !(ins.Operand is FieldReference f) || f.Name != "fuelMix" || !IsI4(ins.Next, 2)) { continue; }
                        if (++twos % 2 == 0) { il.InsertAfter(ins.Next, il.Create(OpCodes.Call, hook)); pitch++; }
                    }
                }
            }
            counts["RealisticOil.RichPitch"] = pitch;
        }

        // A type and its nested types at any depth (UnityScript coroutines are nested twice).
        static IEnumerable<TypeDefinition> AndNested(TypeDefinition type) => new[] { type }.Concat(type.NestedTypes.SelectMany(AndNested));
    }
}
