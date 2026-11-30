using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of CheatNoAirTilt: catalog entry (game side: Driving/CheatNoAirTilt.cs).
    internal static class CheatNoAirTiltPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.NoAirTilt, Name = "No tilt in mid-air", Tab = ModTab.Cheats, Category = "Driving",
            Description = "While no wheel touches the ground, the car cannot pitch or roll any further: it keeps the tilt of the take-off and does not tumble.",
        };
    }
}
