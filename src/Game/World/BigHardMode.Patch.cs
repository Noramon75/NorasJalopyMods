using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of BigHardMode: patch sites (game side: World/BigHardMode.cs). The reset and the
    // traffic lock start from MenuStart and need no site of their own.
    internal static class BigHardModePatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["HardMode"] = 1,
        };

        // Postfix BigHardMode.NewGame(this) at the only ret of MainMenuClickers.EraseSaveData: a
        // new game's money in Hard+.
        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["HardMode"] = Postfix(module, "MainMenuClickers", "EraseSaveData", refs.Get("BigHardMode", "NewGame"));
        }
    }
}
