using System.Collections.Generic;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of CheatRoad: patch sites (game side: World/CheatRoad.cs).
    internal static class CheatRoadPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["Road"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // RouteGenerator.GetRoadCondition ends with this.GetPrecipitation() (which rolls the
            // routes); CheatRoad.Roll(this) sets the road thresholds first and then calls it.
            // Operand-only change, same stack.
            int road = 0;
            foreach (var ins in FindMethod(module, "RouteGenerator", "GetRoadCondition").Body.Instructions)
            {
                if (ins.OpCode == OpCodes.Callvirt && ins.Operand is MethodReference m && m.DeclaringType.Name == "RouteGenerator" && m.Name == "GetPrecipitation")
                {
                    ins.OpCode = OpCodes.Call;
                    ins.Operand = refs.Get("CheatRoad", "Roll");
                    road++;
                }
            }
            counts["Road"] = road;
        }
    }
}
