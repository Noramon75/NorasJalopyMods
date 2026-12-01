using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of CheatWeather: patch sites (game side: World/CheatWeather.cs).
    internal static class CheatWeatherPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["Weather"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // RouteGenerator.GetPrecipitation ends with this.GetRoute1() (the roll); CheatWeather.Roll(this)
            // sets the thresholds first and then calls it. Operand-only change, same stack.
            int weather = 0;
            foreach (var ins in FindMethod(module, "RouteGenerator", "GetPrecipitation").Body.Instructions)
            {
                if (ins.OpCode == OpCodes.Callvirt && ins.Operand is MethodReference m && m.DeclaringType.Name == "RouteGenerator" && m.Name == "GetRoute1")
                {
                    ins.OpCode = OpCodes.Call;
                    ins.Operand = refs.Get("CheatWeather", "Roll");
                    weather++;
                }
            }
            counts["Weather"] = weather;
        }
    }
}
