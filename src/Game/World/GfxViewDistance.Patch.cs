using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of GfxViewDistance: catalog entry (game side: World/GfxViewDistance.cs).
    internal static class GfxViewDistancePatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.ViewDistance, Name = "Longer view distance", Tab = ModTab.Graphics, Category = "Camera & visibility", Warning = true,
            WarningText = "May lower the frame rate.",
            Description = "Doubles the far view distance, halves the fog, and keeps object detail at greater distances.",
        };
    }
}
