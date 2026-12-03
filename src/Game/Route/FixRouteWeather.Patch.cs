using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixRouteWeather: patch sites (game side: Route/FixRouteWeather.cs).
    internal static class FixRouteWeatherPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["RouteWeatherFix"] = 3,
        };

        // GetRoute2: the one "ldarg.0; ldc.i4.3; stfld route3WeatherCode" (the heavy rain branch) gets
        // "call Route2Own; brfalse GAME; ldarg.0; ldc.i4.3; stfld route2WeatherCode; br AFTER" in front.
        // GetPrecipitation: "ldc.i4.s 10; stfld heavyRainChance" (the Turkey legs) gets "call HeavyRain"
        // behind the constant. Both are found by shape; Weather (CheatWeather) replaces another
        // instruction of GetPrecipitation (the final GetRoute1 call).
        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            int sites = 0;
            var route2 = FindMethod(module, "RouteGenerator", "GetRoute2");
            var own = refs.Get("FixRouteWeather", "Route2Own");
            var ownField = route2.Body.Instructions.FirstOrDefault(i => IsField(i, OpCodes.Stfld, "RouteGenerator", "route2WeatherCode"))?.Operand as FieldReference
                ?? throw new PatchException("RouteGenerator.GetRoute2: route2WeatherCode not stored.");
            var il2 = route2.Body.GetILProcessor();
            foreach (var store in route2.Body.Instructions.Where(i => IsField(i, OpCodes.Stfld, "RouteGenerator", "route3WeatherCode")).ToList())
            {
                var value = store.Previous;
                var self = value?.Previous;
                if (value == null || !IsI4(value, 3) || self == null || self.OpCode != OpCodes.Ldarg_0 || store.Next == null) { throw new PatchException("RouteGenerator.GetRoute2: unexpected heavy rain store."); }
                il2.InsertBefore(self, il2.Create(OpCodes.Call, own));
                il2.InsertBefore(self, il2.Create(OpCodes.Brfalse, self));
                il2.InsertBefore(self, il2.Create(OpCodes.Ldarg_0));
                il2.InsertBefore(self, il2.Create(OpCodes.Ldc_I4_3));
                il2.InsertBefore(self, il2.Create(OpCodes.Stfld, ownField));
                il2.InsertBefore(self, il2.Create(OpCodes.Br, store.Next));
                sites++;
            }

            var precipitation = FindMethod(module, "RouteGenerator", "GetPrecipitation");
            var chance = refs.Get("FixRouteWeather", "HeavyRain");
            var il = precipitation.Body.GetILProcessor();
            foreach (var ins in precipitation.Body.Instructions.ToList())
            {
                if (IsI4(ins, 10) && ins.Next != null && IsField(ins.Next, OpCodes.Stfld, "RouteGenerator", "heavyRainChance"))
                {
                    il.InsertAfter(ins, il.Create(OpCodes.Call, chance));
                    sites++;
                }
            }
            counts["RouteWeatherFix"] = sites;
        }
    }
}
