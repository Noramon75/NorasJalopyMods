using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixUncleSilent: patch sites (game side: Uncle/FixUncleSilent.cs).
    internal static class FixUncleSilentPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["UncleSilentFix"] = 2,
        };

        // UncleLogic.BULDialogueA1 and TURKDialogueA1 start DialogueCheck four times: twice in the
        // variant dialogueSelected 0 and once in each of the other two. The second of the four becomes a
        // call of FixUncleSilent.SecondCheck (same stack: the uncle and the name, a Coroutine back).
        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            int sites = 0;
            foreach (string line in new[] { "BULDialogueA1", "TURKDialogueA1" })
            {
                var checks = CoroutineMoveNext(module, "UncleLogic", line).Body.Instructions
                    .Where(i => i.OpCode == OpCodes.Ldstr && (string)i.Operand == "DialogueCheck").Select(i => i.Next).ToList();
                if (checks.Count != 4 || checks[1].OpCode != OpCodes.Callvirt || !(checks[1].Operand is MethodReference m) || m.Name != "StartCoroutine") { continue; }
                checks[1].OpCode = OpCodes.Call;
                checks[1].Operand = refs.Get("FixUncleSilent", "SecondCheck");
                sites++;
            }
            counts["UncleSilentFix"] = sites;
        }
    }
}
