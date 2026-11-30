using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolLaikaAllExtras: catalog entry (game side: LaikaDealer/QolLaikaAllExtras.cs).
    internal static class QolLaikaAllExtrasPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.LaikaAllExtras, Name = "All extras in every Laika shop", Tab = ModTab.QualityOfLife, Category = "Laika shop",
            Description = "Every Laika shop stocks all 7 extras.",
        };
    }
}
