using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolAutoPayFines: catalog entry (game side: Border/QolAutoPayFines.cs).
    internal static class QolAutoPayFinesPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.AutoPayFines, Name = "Automatic fine payment", Tab = ModTab.QualityOfLife, Category = "Border & routes",
            Description = "Automatically pays border fines when the wallet holds enough money.",
        };
    }
}
