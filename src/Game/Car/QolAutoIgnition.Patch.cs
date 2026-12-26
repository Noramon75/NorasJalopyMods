using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolAutoIgnition: patch sites (game side: Car/QolAutoIgnition.cs).
    internal static class QolAutoIgnitionPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["AutoIgnition"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // IgnitionLogic.Update: prefix QolAutoIgnition.Tick(this) (Engine starts when accelerating); it goes in
            // front of the Key bindings extended prefixes. Holding and releasing go through the
            // ignition hooks of Key bindings extended (QolExtraButtons.IgnitionHeld/Released/Hovered).
            counts["AutoIgnition"] = Prefix(module, "IgnitionLogic", "Update", refs.Get("QolAutoIgnition", "Tick"));
        }
    }
}
