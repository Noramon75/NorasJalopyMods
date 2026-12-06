using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixTyreSave: patch sites (game side: Car/FixTyreSave.cs).
    internal static class FixTyreSavePatch
    {
        static readonly string[] Keys = { "flWheelID", "frWheelID", "rlWheelCondition", "rrWheelCondition" };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["TyreSaveFix.Save"] = 4,
            ["TyreSaveFix.Load"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // mainMenu.SaveData: "ldc.i4 222; ldstr key; call ES2.Save<int>(int, string)" for a
            // missing tyre; the call becomes FixTyreSave.SaveMissing(int, string) (same stack).
            var save = FindMethodByName(module, "mainMenu", "SaveData");
            var hook = refs.Get("FixTyreSave", "SaveMissing");
            int sites = 0;
            foreach (var ins in save.Body.Instructions.ToList())
            {
                if (!IsI4(ins, 222) || ins.Next == null || ins.Next.OpCode != OpCodes.Ldstr || !Keys.Contains((string)ins.Next.Operand)) { continue; }
                var call = ins.Next.Next;
                if (call == null || call.OpCode != OpCodes.Call || !(call.Operand is MethodReference m) || m.Name != "Save" || m.DeclaringType.Name != "ES2") { continue; }
                call.Operand = hook;
                sites++;
            }
            counts["TyreSaveFix.Save"] = sites;
            // Prefix FixTyreSave.BeforeLoad(this) in CarPerformance.LoadTyreComponents.
            counts["TyreSaveFix.Load"] = Prefix(module, "CarPerformance", "LoadTyreComponents", refs.Get("FixTyreSave", "BeforeLoad"));
        }
    }
}
