using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixUncleShopStop: patch sites (game side: Uncle/FixUncleShopStop.cs).
    internal static class FixUncleShopStopPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["UncleShopStopFix"] = 1,
        };

        // UncleLogic.HandBrakeCarStopped: "ldfld withinRangeOfMotel" becomes
        // FixUncleShopStop.AtMotel(uncle), same stack.
        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            int sites = 0;
            foreach (var ins in FindMethod(module, "UncleLogic", "HandBrakeCarStopped").Body.Instructions)
            {
                if (!IsField(ins, OpCodes.Ldfld, "UncleLogic", "withinRangeOfMotel")) { continue; }
                ins.OpCode = OpCodes.Call;
                ins.Operand = refs.Get("FixUncleShopStop", "AtMotel");
                sites++;
            }
            counts["UncleShopStopFix"] = sites;
        }
    }
}
