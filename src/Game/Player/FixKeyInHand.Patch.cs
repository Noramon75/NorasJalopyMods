using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixKeyInHand: patch sites (game side: Player/FixKeyInHand.cs).
    internal static class FixKeyInHandPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["KeyInHandFix"] = 2,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Prefix FixKeyInHand.Before(this) and postfix FixKeyInHand.After(this) in DragRigidbody.DropAllItems.
            counts["KeyInHandFix"] = Prefix(module, "DragRigidbody", "DropAllItems", refs.Get("FixKeyInHand", "Before"))
                + Postfix(module, "DragRigidbody", "DropAllItems", refs.Get("FixKeyInHand", "After"));
        }
    }
}
