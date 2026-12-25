using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolTownMarkers: patch sites (game side: World/QolTownMarkers.cs).
    internal static class QolTownMarkersPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["TownMarkers"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["TownMarkers"] = Postfix(module, "Hub_CitySpawn", "Start", refs.Get("QolTownMarkers", "Town"));
        }
    }
}
