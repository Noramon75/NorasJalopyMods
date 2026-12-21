using System.Collections.Generic;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixUncleCrash: patch sites (game side: Uncle/FixUncleCrash.cs).
    internal static class FixUncleCrashPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["UncleCrashFix"] = 5,
        };

        // CarControleScript.OnCollisionEnter: the three "callvirt MonoBehaviour::StartCoroutine(string)"
        // that start CarCollisionLight, CarCollisionMed, and CarCollisionHeavy become a call of
        // FixUncleCrash.Collision (same stack: the uncle's UncleLogic and the name, a Coroutine
        // back, which the game pops). UncleLogic.DialogueCheck (a coroutine starter) gets the
        // refusing prefix FixUncleCrash.Route, and BedLogic.UncleReadyForNextDay a prefix
        // FixUncleCrash.Reset(this).
        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            int sites = 0;
            var hook = refs.Get("FixUncleCrash", "Collision");
            foreach (var ins in FindMethodByName(module, "CarControleScript", "OnCollisionEnter").Body.Instructions)
            {
                if (ins.OpCode != OpCodes.Callvirt || !(ins.Operand is MethodReference m)
                    || m.DeclaringType.Name != "MonoBehaviour" || m.Name != "StartCoroutine"
                    || m.Parameters.Count != 1 || m.Parameters[0].ParameterType.FullName != "System.String") { continue; }
                ins.OpCode = OpCodes.Call;
                ins.Operand = hook;
                sites++;
            }
            sites += SkipPrefixEnumerator(module, "UncleLogic", "DialogueCheck", refs.Get("FixUncleCrash", "Route"));
            sites += Prefix(module, "BedLogic", "UncleReadyForNextDay", refs.Get("FixUncleCrash", "Reset"));
            counts["UncleCrashFix"] = sites;
        }
    }
}
