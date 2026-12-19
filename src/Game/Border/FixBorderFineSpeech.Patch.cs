using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixBorderFineSpeech: patch sites (game side: Border/FixBorderFineSpeech.cs).
    internal static class FixBorderFineSpeechPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["BorderFineSpeechFix"] = 1,
        };

        // Prefix "if (FixBorderFineSpeech.Refuse(this)) return;" in BorderLogic.ActionRelay.
        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["BorderFineSpeechFix"] = SkipPrefix(module, "BorderLogic", "ActionRelay", refs.Get("FixBorderFineSpeech", "Refuse"));
        }
    }
}
