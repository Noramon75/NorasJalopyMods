using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolInsertKey: catalog entry and patch sites (game side: Car/QolInsertKey.cs).
    internal static class QolInsertKeyPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.InsertKey, Name = "Insert the key when getting in", Tab = ModTab.QualityOfLife, Category = "Car",
            Description = "Sitting down in the driver's seat puts the car key into the ignition. The engine is not started.",
        };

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
