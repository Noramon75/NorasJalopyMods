using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of CheatInfiniteMoney: catalog entry and patch sites (game side: Economy/CheatInfiniteMoney.cs).
    internal static class CheatInfiniteMoneyPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.InfiniteMoney, Name = "Infinite money", Tab = ModTab.Cheats, Category = "Money",
            Description = "Sets the wallet to 10,000 and keeps it there when buying or selling.",
        };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["InfiniteMoney"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Wallet.ChangeMoneyPart2: "totalWealth + incomingFunds" -> CheatInfiniteMoney.Add.
            int money = 0;
            foreach (var ins in FindMethod(module, "Wallet", "ChangeMoneyPart2").Body.Instructions)
            {
                if (ins.OpCode == OpCodes.Add && IsField(ins.Previous, OpCodes.Ldfld, "Wallet", "incomingFunds") && IsField(ins.Next, OpCodes.Stfld, "Wallet", "totalWealth"))
                {
                    ins.OpCode = OpCodes.Call;
                    ins.Operand = refs.Get("CheatInfiniteMoney", "Add");
                    money++;
                }
            }
            counts["InfiniteMoney"] = money;
        }
    }
}
