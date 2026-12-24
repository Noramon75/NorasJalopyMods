using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of LanguagePage: patch sites (game side: Shared/Hooks/LanguagePage.cs).
    internal static class LanguagePagePatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["LanguagePage"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["LanguagePage"] = Prefix(module, "TitleFadeIn", "Start", refs.Get("LanguagePage", "Attach"));
        }
    }
}
