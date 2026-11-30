using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolNoDoubleExtras: catalog entry (game side: LaikaDealer/QolNoDoubleExtras.cs).
    internal static class QolNoDoubleExtrasPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.NoDoubleExtras, Name = "Can't buy extras twice", Tab = ModTab.QualityOfLife, Category = "Laika shop",
            Description = "Hides installed extras from the shop. The tool rack stays available until its highest level.",
        };
    }
}
