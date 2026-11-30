using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of CheatSpongeUnlimited: catalog entry and patch sites (game side: Items/CheatSpongeUnlimited.cs).
    internal static class CheatSpongeUnlimitedPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.SpongeUnlimited, Name = "Unlimited sponge", Tab = ModTab.Cheats, Category = "Cleaning",
            Description = "Keeps the sponge clean without needing the bucket.",
        };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["SpongeUnlimited"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Sponge.Dirty: "cleanness = cleanness - 1"; the constant becomes CheatSpongeUnlimited.SpongeCost().
            int sponge = 0;
            var dirty = FindMethod(module, "Sponge", "Dirty").Body.Instructions.ToList();
            for (int i = 1; i < dirty.Count - 2; i++)
            {
                if (IsField(dirty[i - 1], OpCodes.Ldfld, "Sponge", "cleanness") && dirty[i].OpCode == OpCodes.Ldc_I4_1 &&
                    dirty[i + 1].OpCode == OpCodes.Sub && IsField(dirty[i + 2], OpCodes.Stfld, "Sponge", "cleanness"))
                {
                    dirty[i].OpCode = OpCodes.Call;
                    dirty[i].Operand = refs.Get("CheatSpongeUnlimited", "SpongeCost");
                    sponge++;
                }
            }
            counts["SpongeUnlimited"] = sponge;
        }
    }
}
