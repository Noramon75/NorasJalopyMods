using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolJackOnBricks: patch sites (game side: Car/QolJackOnBricks.cs).
    internal static class QolJackOnBricksPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["JackOnBricks"] = 3,
        };

        // Prefix "if (QolJackOnBricks.Down(this)) return;" in CarJack.JackDown, and
        // "if (QolJackOnBricks.Left/Right(this)) return;" in CarLogic.LeftTyresRestricted and
        // RightTyresRestricted.
        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["JackOnBricks"] = SkipPrefix(module, "CarJack", "JackDown", refs.Get("QolJackOnBricks", "Down"))
                + SkipPrefix(module, "CarLogic", "LeftTyresRestricted", refs.Get("QolJackOnBricks", "Left"))
                + SkipPrefix(module, "CarLogic", "RightTyresRestricted", refs.Get("QolJackOnBricks", "Right"));
        }
    }
}
