using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixTutorialOil: patch sites (game side: Menu/FixTutorialOil.cs).
    internal static class FixTutorialOilPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["TutorialOilFix"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // The mix of ES2.Save(3, "fuelTankFuelMix") (ldc.i4.3; ldstr "fuelTankFuelMix") goes
            // through FixTutorialOil.OilMix.
            var method = FindMethod(module, "MainMenuClickers", "StartNewGameSkipTutorial");
            var hook = refs.Get("FixTutorialOil", "OilMix");
            var il = method.Body.GetILProcessor();
            int sites = 0;
            foreach (var ins in method.Body.Instructions.ToList())
            {
                if (IsI4(ins, 3) && ins.Next != null && ins.Next.OpCode == OpCodes.Ldstr && (string)ins.Next.Operand == "fuelTankFuelMix")
                {
                    il.InsertAfter(ins, il.Create(OpCodes.Call, hook));
                    sites++;
                }
            }
            counts["TutorialOilFix"] = sites;
        }
    }
}
