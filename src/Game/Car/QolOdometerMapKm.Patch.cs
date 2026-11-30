using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolOdometerMapKm: catalog entry and patch sites (game side: Car/QolOdometerMapKm.cs).
    internal static class QolOdometerMapKmPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.OdometerMapKm, Name = "Map distance on odometer", Tab = ModTab.QualityOfLife, Category = "Odometer",
            Description = "Adds about the route's map distance to the odometer.",
        };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["OdometerMapKm"] = 4,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            var calc = FindMethod(module, "CarControleScript", "CalculateOdometer");
            // The 32 units per odometer km: "total / 32" in CarLogic.UpdateOdometer and SetOdometer
            // (ldc.i4.s 32; conv.r4) and "total + 32" in CarControleScript.CalculateOdometer and the
            // OdometerGo coroutine (ldc.r4 32); each goes through QolOdometerMapKm.Divisor.
            var divisor = refs.Get("QolOdometerMapKm", "Divisor");
            int map = 0;
            foreach (var m in new[] { FindMethodByName(module, "CarLogic", "UpdateOdometer"), FindMethodByName(module, "CarLogic", "SetOdometer"), calc,
                CoroutineMoveNext(module, "CarControleScript", "OdometerGo") })
            {
                var il = m.Body.GetILProcessor();
                foreach (var ins in m.Body.Instructions.ToList())
                {
                    if (IsR4(ins, 32f)) { il.InsertAfter(ins, il.Create(OpCodes.Call, divisor)); map++; }
                    else if (IsI4(ins, 32) && ins.Next.OpCode == OpCodes.Conv_R4) { il.InsertAfter(ins.Next, il.Create(OpCodes.Call, divisor)); map++; }
                }
            }
            counts["OdometerMapKm"] = map;
        }
    }
}
