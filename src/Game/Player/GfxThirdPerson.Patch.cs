using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of GfxThirdPerson: patch sites (game side: Player/GfxThirdPerson.cs).
    internal static class GfxThirdPersonPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["ThirdPerson"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["ThirdPerson"] = Prefix(module, "RouteGenerator", "Start", refs.Get("GfxThirdPerson", "Attach"));
        }
    }
}
