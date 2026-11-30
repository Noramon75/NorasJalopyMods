using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolAutoPassport: catalog entry (game side: Border/QolAutoPassport.cs).
    internal static class QolAutoPassportPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.AutoPassport, Name = "Automatic passport handover", Tab = ModTab.QualityOfLife, Category = "Border & routes",
            Description = "Automatically hands over the passport at the border window.",
        };
    }
}
