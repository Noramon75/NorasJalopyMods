using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of HandClick: patch sites (game side: Shared/Hooks/HandClick.cs).
    internal static class HandClickPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["HandClick"] = 1,
        };

        // DragRigidbody.Update casts two rays with a layer mask: the first every frame for what the
        // player looks at, the second at the click. The second becomes HandClick.Raycast (same stack).
        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            var casts = FindMethod(module, "DragRigidbody", "Update").Body.Instructions
                .Where(i => IsCall(i, "System.Boolean UnityEngine.Physics::Raycast(UnityEngine.Ray,UnityEngine.RaycastHit&,System.Single,System.Int32)")).ToList();
            if (casts.Count != 2) { counts["HandClick"] = 0; return; }
            casts[1].Operand = refs.Get("HandClick", "Raycast");
            counts["HandClick"] = 1;
        }
    }
}
