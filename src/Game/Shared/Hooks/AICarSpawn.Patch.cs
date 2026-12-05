using System.Collections.Generic;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of AICarSpawn: patch sites (game side: Shared/Hooks/AICarSpawn.cs).
    internal static class AICarSpawnPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["AICarSpawn"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // SpawnContinue.Start calls this.SpawnAICars() once; AICarSpawn.Spawn(this) decides the
            // count and calls SpawnAICars itself when the game's count applies. Operand-only change.
            int sites = 0;
            foreach (var ins in FindMethod(module, "SpawnContinue", "Start").Body.Instructions)
            {
                if (ins.OpCode == OpCodes.Callvirt && ins.Operand is MethodReference m && m.DeclaringType.Name == "SpawnContinue" && m.Name == "SpawnAICars")
                {
                    ins.OpCode = OpCodes.Call;
                    ins.Operand = refs.Get("AICarSpawn", "Spawn");
                    sites++;
                }
            }
            counts["AICarSpawn"] = sites;
        }
    }
}
