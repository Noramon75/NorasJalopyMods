using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of GfxThirdPerson: catalog entry and patch sites (game side: Player/GfxThirdPerson.cs).
    internal static class GfxThirdPersonPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.ThirdPerson, Name = "Third-person view", Tab = ModTab.Graphics, Category = "Camera & visibility", Warning = true,
            WarningText = "The camera may clip into walls or trees. The mouse still aims from the driver's seat.",
            Description = "Press V in the car to switch between the driver's view and a camera behind the car.",
        };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["ThirdPerson"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["ThirdPerson"] = Prefix(module, "RouteGenerator", "Start", refs.Get("GfxThirdPerson", "Attach"));
        }
    }
}
