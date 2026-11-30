using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of CheatWeather: catalog entry and patch sites (game side: World/CheatWeather.cs).
    internal static class CheatWeatherPatch
    {
        // One switch per weather, on = it can occur (the game's default).
        internal static readonly ModInfo[] Infos =
        {
            Weather(ModKeys.WeatherNoSun, "Sun"),
            Weather(ModKeys.WeatherNoLightRain, "Light rain"),
            Weather(ModKeys.WeatherNoHeavyRain, "Heavy rain"),
            Weather(ModKeys.WeatherNoFog, "Fog"),
        };

        static ModInfo Weather(string key, string name) => new ModInfo
        {
            Key = key, Name = name, Tab = ModTab.Cheats, Category = "Weather", Inverted = true, Description = "",
            KeepOne = "at least one weather has to stay possible.",
        };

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
