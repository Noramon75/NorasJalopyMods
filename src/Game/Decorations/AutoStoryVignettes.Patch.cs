using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of AutoStoryVignettes: patch sites (game side: Decorations/AutoStoryVignettes.cs).
    internal static class AutoStoryVignettesPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["StoryVignettes"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["StoryVignettes"] = Postfix(FindMethodByName(module, "mainMenu", "SaveData"), refs.Get("AutoStoryVignettes", "Saved"));
        }
    }
}
