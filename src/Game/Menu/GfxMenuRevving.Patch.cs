using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of GfxMenuRevving: catalog entry (game side: Menu/GfxMenuRevving.cs).
    internal static class GfxMenuRevvingPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.MenuRevving, Name = "Revving in the main menu", Tab = ModTab.Graphics, Category = "Sounds",
            Description = "The Laika in the main menu starts its engine and revs it now and then. It does not drive off.",
        };
    }
}
