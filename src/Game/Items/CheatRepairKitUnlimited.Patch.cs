using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of CheatRepairKitUnlimited: catalog entry (game side: Items/CheatRepairKitUnlimited.cs).
    internal static class CheatRepairKitUnlimitedPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.RepairKitUnlimited, Name = "Unlimited repair kit", Tab = ModTab.Cheats, Category = "Repairs",
            Description = "Prevents the repair kit from being used up.",
        };
    }
}
