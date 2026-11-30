using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolMirrorPosition: catalog entry and patch sites (game side: Car/QolMirrorPosition.cs).
    internal static class QolMirrorPositionPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.MirrorPosition, Name = "Wing mirror position", Tab = ModTab.QualityOfLife, Category = "Car",
            Description = "Sets the wing mirror to its second position when loading the game.",
        };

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
