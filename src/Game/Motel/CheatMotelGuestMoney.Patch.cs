using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of CheatMotelGuestMoney: catalog entry and patch sites (game side: Motel/CheatMotelGuestMoney.cs).
    internal static class CheatMotelGuestMoneyPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.MotelGuestMoney, Name = "Motel guests give money", Tab = ModTab.Cheats, Category = "Money",
            Description = "Controls whether motel guests slide money under the door when you knock.",
            Options =
            {
                new ModOption("game", "at random", 1, SwitchTone.Partial),
                new ModOption("always", "always", 2, SwitchTone.On),
                new ModOption("never", "never", 0, SwitchTone.Red),
            }
        };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["MotelGuestMoney"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // MotelLogic.SetGuests: Random.Range(0, 100) per door -> CheatMotelGuestMoney.GuestRoll.
            int guests = 0;
            foreach (var ins in FindMethod(module, "MotelLogic", "SetGuests").Body.Instructions)
            {
                if (IsCall(ins, IntRange) && IsI4(ins.Previous, 100) && IsI4(ins.Previous.Previous, 0)) { ins.Operand = refs.Get("CheatMotelGuestMoney", "GuestRoll"); guests++; }
            }
            counts["MotelGuestMoney"] = guests;
        }
    }
}
