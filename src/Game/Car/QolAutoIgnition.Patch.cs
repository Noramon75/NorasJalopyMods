using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolAutoIgnition: catalog entry and patch sites (game side: Car/QolAutoIgnition.cs).
    internal static class QolAutoIgnitionPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.AutoIgnition, Name = "Automatic ignition", Tab = ModTab.QualityOfLife, Category = "Driving",
            Description = "In the driver's seat with the key inserted, holding accelerate or reverse starts the engine and drives off.",
            Help = "Holding accelerate or reverse cranks the engine like holding the ignition key; battery, fuel, and parts decide as in the game whether it starts. After a failed start, press again. Once the engine runs with the key still held, the handbrake is released as with a click on the steering wheel. Gamepads are not covered.",
        };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["AutoIgnition"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // IgnitionLogic.Update: prefix QolAutoIgnition.Tick(this) (Automatic ignition); it goes in
            // front of the Extra key bindings prefixes. Holding and releasing go through the
            // ignition hooks of Extra key bindings (QolExtraButtons.IgnitionHeld/Released/Hovered).
            counts["AutoIgnition"] = Prefix(module, "IgnitionLogic", "Update", refs.Get("QolAutoIgnition", "Tick"));
        }
    }
}
