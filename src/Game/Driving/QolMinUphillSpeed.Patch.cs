using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolMinUphillSpeed: catalog entry (game side: Driving/QolMinUphillSpeed.cs).
    internal static class QolMinUphillSpeedPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.MinUphillSpeed, Name = "Minimum uphill speed", Tab = ModTab.QualityOfLife, Category = "Driving", Warning = true,
            WarningText = "Wheels may spin on wet or steep roads.",
            Description = "Below 30 km/h the car gets up to twice the power uphill.",
        };
    }
}
