using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolPushTurned: patch sites (game side: Car/QolPushTurned.cs).
    internal static class QolPushTurnedPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["PushTurned"] = 2,
        };

        // Prefix QolPushTurned.Start(this) in CarLogic.PushCarGo and QolPushTurned.Stop(this) in
        // CarLogic.PushCarStop.
        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["PushTurned"] = Prefix(module, "CarLogic", "PushCarGo", refs.Get("QolPushTurned", "Start"))
                + Prefix(module, "CarLogic", "PushCarStop", refs.Get("QolPushTurned", "Stop"));
        }
    }
}
