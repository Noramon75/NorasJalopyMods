using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolAutoRoute: catalog entry and patch sites (game side: Route/QolAutoRoute.cs).
    internal static class QolAutoRoutePatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.AutoRoute, Name = "Automatic route selection", Tab = ModTab.QualityOfLife, Category = "Border & routes", Warning = true,
            WarningText = "Drive up to a gate slowly: it only starts to open about 12 m before it, and a car that hits it can block it. Near the town gate the route is also chosen before you pick one yourself or turn around, which can get in the way when the motel is close to it.",
            Description = "Selects the first route at the border, the home gate, and the town gates when none is chosen.",
        };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["BorderAuto.Approach"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["BorderAuto.Approach"] = Prefix(module, "CarLogic", "Update", refs.Get("QolAutoRoute", "Approach"));
        }
    }
}
