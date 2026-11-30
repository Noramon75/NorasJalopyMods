using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of CheatWreckParts: catalog entry and patch sites (game side: Loot/CheatWreckParts.cs).
    internal static class CheatWreckPartsPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.WreckParts, Name = "Fully stocked wrecks", Tab = ModTab.Cheats, Category = "Parts",
            Description = "Abandoned wrecks always hold every engine part and four tyres.",
            // The game's boot bug would cost such a wreck its tyres.
            Requires = { ModKeys.WreckBootFix },
        };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["WreckParts.Roll"] = 7,
            ["WreckParts.Tyres"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // abandonCar.Spawn<Part>: the roll Random.Range(0, 101) -> CheatWreckParts.WreckRoll (spawned above 75).
            int wreck = 0;
            foreach (string part in new[] { "SpawnEngine", "SpawnAirFilter", "SpawnCarburettor", "SpawnIgnitionCoil", "SpawnFuelTank", "SpawnBattery", "SpawnWaterTank" })
            {
                foreach (var ins in FindMethod(module, "abandonCar", part).Body.Instructions)
                {
                    if (IsCall(ins, IntRange) && IsI4(ins.Previous, 101) && IsI4(ins.Previous.Previous, 0)) { ins.Operand = refs.Get("CheatWreckParts", "WreckRoll"); wreck++; }
                }
            }
            counts["WreckParts.Roll"] = wreck;

            // abandonCar.SpawnTyre: the first compare "roll <= 25" reads the roll from local 1; after
            // that load "call CheatWreckParts.WreckTyres; dup; stloc.1" so every later compare sees the result.
            var tyres = FindMethod(module, "abandonCar", "SpawnTyre");
            var wil = tyres.Body.GetILProcessor();
            int tyreRolls = 0;
            foreach (var ins in tyres.Body.Instructions.ToList())
            {
                if (IsLdloc(ins, 1) && IsI4(ins.Next, 25) && IsBle(ins.Next.Next))
                {
                    var call = wil.Create(OpCodes.Call, refs.Get("CheatWreckParts", "WreckTyres"));
                    var dup = wil.Create(OpCodes.Dup);
                    wil.InsertAfter(ins, call);
                    wil.InsertAfter(call, dup);
                    wil.InsertAfter(dup, wil.Create(OpCodes.Stloc_1));
                    tyreRolls++;
                }
            }
            counts["WreckParts.Tyres"] = tyreRolls;
        }
    }
}
