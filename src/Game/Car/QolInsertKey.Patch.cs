using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolInsertKey: patch sites (game side: Car/QolInsertKey.cs).
    internal static class QolInsertKeyPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["InsertKey"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // SeatLogic.Trigger (click on the driver's seat): postfix QolInsertKey.Seated(this).
            counts["InsertKey"] = Postfix(module, "SeatLogic", "Trigger", refs.Get("QolInsertKey", "Seated"));
        }
    }
}
