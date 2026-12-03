using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixParkedGrip: patch sites (game side: Car/FixParkedGrip.cs).
    internal static class FixParkedGripPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["ParkedGripFix"] = 2,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // CarPerformance.UpdateGrip(wheelID, ...): prefix "ldarg.0; ldarg.1; call Before", and the
            // method's only ret becomes "ldarg.0" (branches to it stay valid) followed by
            // "ldarg.1; call After; ret".
            var method = FindMethodByName(module, "CarPerformance", "UpdateGrip");
            var rets = method.Body.Instructions.Where(i => i.OpCode == OpCodes.Ret).ToList();
            if (rets.Count != 1 || method.Body.HasExceptionHandlers) { throw new PatchException("CarPerformance.UpdateGrip: expected one ret and no handlers."); }
            var il = method.Body.GetILProcessor();
            var first = method.Body.Instructions[0];
            il.InsertBefore(first, il.Create(OpCodes.Ldarg_0));
            il.InsertBefore(first, il.Create(OpCodes.Ldarg_1));
            il.InsertBefore(first, il.Create(OpCodes.Call, refs.Get("FixParkedGrip", "Before")));
            var ret = rets[0];
            var arg = il.Create(OpCodes.Ldarg_1);
            var call = il.Create(OpCodes.Call, refs.Get("FixParkedGrip", "After"));
            ret.OpCode = OpCodes.Ldarg_0;
            il.InsertAfter(ret, arg);
            il.InsertAfter(arg, call);
            il.InsertAfter(call, il.Create(OpCodes.Ret));
            counts["ParkedGripFix"] = 2;
        }
    }
}
