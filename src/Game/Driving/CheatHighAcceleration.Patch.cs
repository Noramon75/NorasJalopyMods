using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of CheatHighAcceleration: patch sites (game side: Driving/CheatHighAcceleration.cs).
    internal static class CheatHighAccelerationPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["HighAcceleration.Push"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Acceleration boosted also when pushing the car by hand: prefix CheatHighAcceleration.PushPower(this)
            // in DragRigidbody.Start raises the force of a push (pushPower; the scene data sets it to
            // 2,000,000, over the constructor's 500).
            counts["HighAcceleration.Push"] = Prefix(module, "DragRigidbody", "Start", refs.Get("CheatHighAcceleration", "PushPower"));
        }
    }
}
