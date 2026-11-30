using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolCloseDoors: catalog entry (game side: Car/QolCloseDoors.cs).
    internal static class QolCloseDoorsPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.CloseDoors, Name = "Close doors when driving off", Tab = ModTab.QualityOfLife, Category = "Car",
            Description = "Releasing the handbrake closes the driver's and passenger's door. Locked doors stay as they are.",
        };
    }
}
