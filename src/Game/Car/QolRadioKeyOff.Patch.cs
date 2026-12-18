using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolRadioKeyOff: patch sites (game side: Radio/QolRadioKeyOff.cs).
    internal static class QolRadioKeyOffPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["RadioKeyOff"] = 1,
        };

        // IgnitionLogic.TurnBack: the "RadioFreqLogic.TurnRadioOff()" call (under "if radioOn", when the
        // engine is turned back to the off position) goes to QolRadioKeyOff.TurnOff, which returns the
        // original enumerator or an empty one.
        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["RadioKeyOff"] = ReplaceCall(CoroutineMoveNext(module, "IgnitionLogic", "TurnBack"), "RadioFreqLogic", "TurnRadioOff", refs.Get("QolRadioKeyOff", "TurnOff"));
        }
    }
}
