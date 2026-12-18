using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolNoWindowCracks: patch sites (game side: Car/QolNoWindowCracks.cs).
    internal static class QolNoWindowCracksPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["NoWindowCracks"] = 2,
        };

        // Postfix QolNoWindowCracks.Clear at the end of the two methods that set the alpha of the
        // glass damage overlays: CarLogic.CarDamageUp and CarLogic.LowerEngineDamage.
        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            var hook = refs.Get("QolNoWindowCracks", "Clear");
            counts["NoWindowCracks"] = Postfix(module, "CarLogic", "CarDamageUp", hook) + Postfix(module, "CarLogic", "LowerEngineDamage", hook);
        }
    }
}
