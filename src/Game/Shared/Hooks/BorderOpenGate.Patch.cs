using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of BorderOpenGate: patch sites (game side: Shared/Hooks/BorderOpenGate.cs).
    internal static class BorderOpenGatePatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["BorderAuto.EnsureRoute"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["BorderAuto.EnsureRoute"] = Prefix(module, "BorderLogic", "OpenGate", refs.Get("BorderOpenGate", "EnsureRoute"));
        }
    }
}
