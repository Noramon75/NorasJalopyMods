using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixEngineRemoved: patch sites (game side: Car/FixEngineRemoved.cs).
    internal static class FixEngineRemovedPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["EngineRemovedFix"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // CarLogic.DrivingStop: after "carDriver.currentSpeed = 0" the engine's pitch is read from
            // installedEngine (and the tank's mix) and written to the engine's AudioSource ("set_pitch").
            // "ldarg.0; call FixEngineRemoved.NoEngine; brtrue end" in front of that part jumps to the
            // instruction after the write when there is no engine.
            var method = FindMethod(module, "CarLogic", "DrivingStop");
            var il = method.Body.GetILProcessor();
            var stores = method.Body.Instructions.Where(i => IsField(i, OpCodes.Stfld, "CarControleScript", "currentSpeed")).ToList();
            var pitch = method.Body.Instructions.Where(i => i.OpCode == OpCodes.Callvirt && i.Operand is MethodReference m && m.Name == "set_pitch" && m.DeclaringType.Name == "AudioSource").ToList();
            if (stores.Count != 1 || pitch.Count != 1) { counts["EngineRemovedFix"] = 0; return; }
            var start = stores[0].Next;
            var end = pitch[0].Next;
            var check = il.Create(OpCodes.Ldarg_0);
            il.InsertBefore(start, check);
            il.InsertBefore(start, il.Create(OpCodes.Call, refs.Get("FixEngineRemoved", "NoEngine")));
            il.InsertBefore(start, il.Create(OpCodes.Brtrue, end));
            // Nothing jumps to the start of the part in the original, but a branch that did would have to run the check.
            foreach (var ins in method.Body.Instructions.Where(i => i != check && i.Operand == start)) { ins.Operand = check; }
            counts["EngineRemovedFix"] = 1;
        }
    }
}
