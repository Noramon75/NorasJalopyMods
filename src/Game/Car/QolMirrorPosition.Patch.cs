using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolMirrorPosition: patch sites (game side: Car/QolMirrorPosition.cs).
    internal static class QolMirrorPositionPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["MirrorPosition"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["MirrorPosition"] = Prefix(module, "MirrorLogic", "Start", refs.Get("QolMirrorPosition", "Mirror"));
        }
    }
}
