using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixUncleRoomDoor: patch sites (game side: Uncle/FixUncleRoomDoor.cs).
    internal static class FixUncleRoomDoorPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["UncleRoomDoorFix"] = 1,
        };

        // In the coroutine UncleLogic.UncleToMotelLobby, "ldfld MotelLogic.lobbyNode" becomes
        // "call FixUncleRoomDoor.Target" (same stack: the motel, a Transform back).
        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            int sites = 0;
            foreach (var ins in CoroutineMoveNext(module, "UncleLogic", "UncleToMotelLobby").Body.Instructions.Where(i => IsField(i, OpCodes.Ldfld, "MotelLogic", "lobbyNode")).ToList())
            {
                ins.OpCode = OpCodes.Call;
                ins.Operand = refs.Get("FixUncleRoomDoor", "Target");
                sites++;
            }
            counts["UncleRoomDoorFix"] = sites;
        }
    }
}
