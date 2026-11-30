using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolCloseBootAndBonnet: catalog entry (game side: Car/QolCloseBootAndBonnet.cs).
    internal static class QolCloseBootAndBonnetPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.CloseBootAndBonnet, Name = "Close boot and bonnet when driving off", Tab = ModTab.QualityOfLife, Category = "Car",
            Description = "Releasing the handbrake closes an open boot and bonnet.",
        };
    }
}
