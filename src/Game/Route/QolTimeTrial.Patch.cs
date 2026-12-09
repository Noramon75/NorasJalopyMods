using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolTimeTrial: patch sites (game side: Route/QolTimeTrial.cs).
    internal static class QolTimeTrialPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["TimeTrial"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Prefix "if (QolTimeTrial.PageTurn(this)) return;" in mapPageTurner.Trigger: the
            // travel book's page corners turn through the records pages.
            counts["TimeTrial"] = SkipPrefix(module, "mapPageTurner", "Trigger", refs.Get("QolTimeTrial", "PageTurn"));
        }
    }
}
