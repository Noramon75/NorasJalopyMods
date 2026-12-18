using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of BigHardUnpaidJack: patch site (game side: Items/BigHardUnpaidJack.cs).
    internal static class BigHardUnpaidJackPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["HardUnpaidJack"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Return BigHardUnpaidJack.Refuse(this) from CarJack.JackUp when it is not null.
            counts["HardUnpaidJack"] = SkipPrefixEnumerator(module, "CarJack", "JackUp", refs.Get("BigHardUnpaidJack", "Refuse"));
        }
    }
}
