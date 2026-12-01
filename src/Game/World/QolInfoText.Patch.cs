using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolInfoText: patch sites (game side: World/QolInfoText.cs).
    internal static class QolInfoTextPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["InfoText.LockMap"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // World info: QolInfoText.BeforeLock(this) in MapRelay.LockMap, which every way of
            // choosing a route runs; the scene before the leg spawns is World info's baseline.
            counts["InfoText.LockMap"] = Prefix(module, "MapRelay", "LockMap", refs.Get("QolInfoText", "BeforeLock"));
        }
    }
}
