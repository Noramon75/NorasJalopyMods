using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixWreckBoot: catalog entry and patch sites (game side: Loot/FixWreckBoot.cs).
    internal static class FixWreckBootPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.WreckBootFix, Name = "Fix error in wreck generation", Tab = ModTab.QualityOfLife, Category = "Stability",
            Description = "Fixes a game error that leaves about one wreck in 16 without tyres and licence plate.",
            Help = "When the game fills the boot of an abandoned wreck, nine of its ten checks are off by one. About one wreck in 16 then hits an entry that does not exist: the game stops filling that wreck, so it gets no more boot items, no tyres, and no licence plate, and the log shows an IndexOutOfRangeException in abandonCar.SpawnBoot.\n\nWith the fix that roll gives a paint can or a decal instead, as the game's own tenth check already does.\n\nFully stocked wrecks needs it and switches it on.",
        };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["WreckBootFix"] = 9,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["WreckBootFix"] = PatchBootLength(FindMethod(module, "abandonCar", "SpawnBoot"), refs.Get("FixWreckBoot", "BootLength"));
        }

        // abandonCar.SpawnBoot: "bootSpawns.Length" (ldfld bootSpawns; ldlen; conv.i4, or a
        // get_Length call) directly before a "ble" goes through FixWreckBoot.BootLength (int in, int out);
        // the one compare the game already writes as "blt" is left alone.
        internal static int PatchBootLength(MethodDefinition method, MethodReference hook)
        {
            int n = 0;
            var il = method.Body.GetILProcessor();
            foreach (var ins in method.Body.Instructions.ToList())
            {
                if (!IsField(ins, OpCodes.Ldfld, "abandonCar", "bootSpawns")) { continue; }
                Instruction last = ins.Next;
                if (last == null) { continue; }
                if (last.OpCode == OpCodes.Ldlen && last.Next != null && last.Next.OpCode == OpCodes.Conv_I4) { last = last.Next; }
                else if (!((last.OpCode == OpCodes.Call || last.OpCode == OpCodes.Callvirt) && last.Operand is MethodReference m && m.Name.Equals("get_Length", StringComparison.OrdinalIgnoreCase))) { continue; }
                var branch = last.Next;
                if (branch == null || (branch.OpCode != OpCodes.Ble && branch.OpCode != OpCodes.Ble_S)) { continue; }
                il.InsertAfter(last, il.Create(OpCodes.Call, hook));
                n++;
            }
            return n;
        }
    }
}
