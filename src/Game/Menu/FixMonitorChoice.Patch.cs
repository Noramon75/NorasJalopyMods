using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixMonitorChoice: patch sites (game side: Menu/FixMonitorChoice.cs).
    internal static class FixMonitorChoicePatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["MonitorChoiceFix"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["MonitorChoiceFix"] = Prefix(module, "MainMenuBook", "SetLists", refs.Get("FixMonitorChoice", "Load"));
        }
    }
}
