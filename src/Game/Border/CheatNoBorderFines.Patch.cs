using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of CheatNoBorderFines: catalog entry and patch sites (game side: Border/CheatNoBorderFines.cs).
    internal static class CheatNoBorderFinesPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.NoBorderFines, Name = "No border fines", Tab = ModTab.Cheats, Category = "Border",
            Description = "Disables border fines for driving offences and illegal goods.",
        };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["NoBorderFines.Driving"] = 2,
            ["NoBorderFines.Goods"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // CarLogic.TrafficLightPenalty and PenaltyUp: "penaltyFare + 10" goes through CheatNoBorderFines.Penalty.
            var penalty = refs.Get("CheatNoBorderFines", "Penalty");
            int driving = 0;
            foreach (var name in new[] { "TrafficLightPenalty", "PenaltyUp" })
            {
                var m = FindMethod(module, "CarLogic", name);
                var il = m.Body.GetILProcessor();
                foreach (var ins in m.Body.Instructions.ToList())
                {
                    if (ins.OpCode == OpCodes.Add && IsField(ins.Next, OpCodes.Stfld, "CarLogic", "penaltyFare"))
                    {
                        il.InsertAfter(ins, il.Create(OpCodes.Call, penalty));
                        driving++;
                    }
                }
            }
            counts["NoBorderFines.Driving"] = driving;
            counts["NoBorderFines.Goods"] = Prefix(module, "BorderLogic", "BannedGoodsSearch", refs.Get("CheatNoBorderFines", "Search"));
        }
    }
}
