using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolMotelRoom1A: catalog entry and patch sites (game side: Motel/QolMotelRoom1A.cs).
    internal static class QolMotelRoom1APatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.MotelRoom1A, Name = "Always room 1A", Tab = ModTab.QualityOfLife, Category = "Motel",
            Description = "Always assigns motel room 1A.",
        };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["MotelRoom1A"] = 2,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Motel: roomNumber = Random.Range(0, roomKey.Length) in the start coroutine, and the
            // fallback Random.Range(0, roomBeds.Length) in WakeUpInTown -> QolMotelRoom1A.Room.
            var room = refs.Get("QolMotelRoom1A", "Room");
            int rooms = 0;
            foreach (var ins in CoroutineMoveNext(module, "MotelLogic", "Start").Body.Instructions)
            {
                if (IsCall(ins, IntRange) && IsField(ins.Next, OpCodes.Stfld, "MotelLogic", "roomNumber")) { ins.Operand = room; rooms++; }
            }
            foreach (var ins in FindMethod(module, "MotelLogic", "WakeUpInTown").Body.Instructions)
            {
                if (IsCall(ins, IntRange) && ins.Previous.Previous != null && IsField(ins.Previous.Previous, OpCodes.Ldfld, "MotelLogic", "roomBeds")) { ins.Operand = room; rooms++; }
            }
            counts["MotelRoom1A"] = rooms;
        }
    }
}
