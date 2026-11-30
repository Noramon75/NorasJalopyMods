using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolBorderDriveOn: catalog entry (game side: Border/QolBorderDriveOn.cs).
    internal static class QolBorderDriveOnPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.BorderDriveOn, Name = "Drive on after border control", Tab = ModTab.QualityOfLife, Category = "Border & routes",
            Description = "When the border lets you pass, the handbrake is released as with a click on the steering wheel.",
        };
    }
}
