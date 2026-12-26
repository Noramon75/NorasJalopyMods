using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixEmptyTank: patch sites (game side: Car/FixEmptyTank.cs).
    internal static class FixEmptyTankPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["EmptyTankFix"] = 4,
        };

        // The places where the game finds the installed tank empty: CarLogic.OutOfFuel (driving, once
        // per frame while empty), and the clamps "currentFuelAmount = 0" of CarControleScript.Update
        // (the key boost) and of the two IgnitionLogic coroutines (starting the engine with an empty
        // tank, the handbrake stop). The clamp's "stfld" becomes a call taking the tank and the value.
        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            var clamp = refs.Get("FixEmptyTank", "Clamp");
            counts["EmptyTankFix"] = Prefix(module, "CarLogic", "OutOfFuel", refs.Get("FixEmptyTank", "Empty"))
                + ZeroStoreToHook(module, "CarControleScript", "EngineComponent", "currentFuelAmount", clamp)
                + ZeroStoreToHook(module, "IgnitionLogic", "EngineComponent", "currentFuelAmount", clamp);
        }
    }
}
