using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of HelperPickUpKeys: patch sites (game side: Controls/HelperPickUpKeys.cs).
    internal static class HelperPickUpKeysPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["ExtraButtons.PickUps"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Travel book, Laika manual, passport, wallet: HelperPickUpKeys.Press(this) in
            // DragRigidbody.Update sends the item in the car "PickUp" as a click on it does.
            counts["ExtraButtons.PickUps"] = Prefix(module, "DragRigidbody", "Update", refs.Get("HelperPickUpKeys", "Press"));
        }
    }
}
