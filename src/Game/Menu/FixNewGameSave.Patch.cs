using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixNewGameSave: patch sites (game side: Menu/FixNewGameSave.cs).
    internal static class FixNewGameSavePatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["NewGameSaveFix"] = 1,
        };

        // Postfix FixNewGameSave.Erase(this) at the only ret of MainMenuClickers.EraseSaveData.
        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["NewGameSaveFix"] = Postfix(module, "MainMenuClickers", "EraseSaveData", refs.Get("FixNewGameSave", "Erase"));
        }
    }
}
