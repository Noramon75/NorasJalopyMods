using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixTyreCleaning: patch sites (game side: Car/FixTyreCleaning.cs).
    internal static class FixTyreCleaningPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["TyreCleaningFix"] = 5,
        };

        // HoldingLogic: the four "CarLogic.<position>WheelDirt = tyre.GetChild(1)" stores get the
        // stfld replaced by a call taking the car logic and the dirt object, so the hook stores it and
        // sets the tyre's position. Sponge.Action: the "ldfld CarLogic::rlWheelDirt" after the test of
        // FrameDirt.rightFrontTyre becomes a call taking the car logic and returning the dirt object.
        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            int sites = 0;
            foreach (var position in new[] { "fl", "fr", "rl", "rr" })
            {
                sites += FieldStoreToHook(module, "HoldingLogic", "CarLogic", position + "WheelDirt", refs.Get("FixTyreCleaning", "Fit" + position.ToUpperInvariant()));
            }
            var action = FindMethod(module, "Sponge", "Action");
            var test = action.Body.Instructions.Single(i => IsField(i, OpCodes.Ldfld, "FrameDirt", "rightFrontTyre"));
            for (var ins = test.Next; ins != null; ins = ins.Next)
            {
                if (!IsField(ins, OpCodes.Ldfld, "CarLogic", "rlWheelDirt")) { continue; }
                ins.OpCode = OpCodes.Call;
                ins.Operand = refs.Get("FixTyreCleaning", "FrontRightDirt");
                sites++;
                break;
            }
            counts["TyreCleaningFix"] = sites;
        }
    }
}
