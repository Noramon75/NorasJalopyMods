using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of CarDrivingGo: patch sites (game side: Shared/Hooks/CarDrivingGo.cs).
    internal static class CarDrivingGoPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["CloseOnDrivingOff"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // CarLogic.DrivingGo (handbrake lever and key both end in it): prefix CarDrivingGo.DrivingGo(this).
            counts["CloseOnDrivingOff"] = Prefix(module, "CarLogic", "DrivingGo", refs.Get("CarDrivingGo", "DrivingGo"));
        }
    }
}
