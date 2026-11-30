using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolSlopeAssist: catalog entry (game side: Driving/QolSlopeAssist.cs).
    internal static class QolSlopeAssistPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.SlopeAssist, Name = "Less slope braking", Tab = ModTab.QualityOfLife, Category = "Driving", Warning = true,
            WarningText = "Wheels may spin on wet or steep roads.",
            Description = "Reduces speed loss when driving uphill.",
            Help = "Uphill, with throttle, the driven wheels get up to half again as much power, depending on the slope. On the flat nothing changes, and the top speed stays the same.",
        };
    }
}
