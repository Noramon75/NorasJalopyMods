using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of CheatHighAcceleration: catalog entry and patch sites (game side: Driving/CheatHighAcceleration.cs).
    internal static class CheatHighAccelerationPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.HighAcceleration, Name = "High acceleration", Tab = ModTab.Cheats, Category = "Driving", Warning = true,
            WarningText = "Wheels may spin, and the car is hard to control on wet roads.",
            Description = "The car accelerates three times as fast, forwards and in reverse, and a push by hand moves it three times as hard; the top speeds stay the same.",
            // Both raise the same torque; together uphill they gave up to 4.5 times.
            Conflicts =
            {
                new ModConflict(ModKeys.SlopeAssist, "High acceleration already gives the car more power uphill too."),
                new ModConflict(ModKeys.MinUphillSpeed, "High acceleration already gives the car more power uphill too."),
            },
        };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["HighAcceleration.Push"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // High acceleration also when pushing the car by hand: prefix CheatHighAcceleration.PushPower(this)
            // in DragRigidbody.Start raises the force of a push (pushPower; the scene data sets it to
            // 2,000,000, over the constructor's 500).
            counts["HighAcceleration.Push"] = Prefix(module, "DragRigidbody", "Start", refs.Get("CheatHighAcceleration", "PushPower"));
        }
    }
}
