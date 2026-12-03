using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixFuelLeak: patch sites (game side: Car/FixFuelLeak.cs).
    internal static class FixFuelLeakPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["FuelLeakFix"] = 1,
        };

        // EngineComponent.LeakFuel: the one "call Time.get_deltaTime" gets the mod's call instead. The
        // subtraction after it is No wear and drain's site; this changes an instruction before it,
        // so the two work in either order.
        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            var method = FindMethod(module, "EngineComponent", "LeakFuel");
            var hook = refs.Get("FixFuelLeak", "Seconds");
            int sites = 0;
            foreach (var ins in method.Body.Instructions.Where(i => IsCall(i, "System.Single UnityEngine.Time::get_deltaTime()")).ToList())
            {
                ins.Operand = hook;
                sites++;
            }
            counts["FuelLeakFix"] = sites;
        }
    }
}
