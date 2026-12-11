using System.Collections.Generic;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // The closed place of a barrier for the mods that close an outbound post's barrier (Barrier
    // closes behind the car, Border zone; hook BorderUpdate). BorderLogic.CloseGate tweens the gate
    // to gatePos[0], a local position stored in the scene. The game itself never closes an
    // outbound barrier, and the outbound post of Sturovo (the first border of every run) has
    // gatePos[0] left at (0, 0, 0): CloseGate would move its gate to the town's origin instead of
    // across the road. Every other post's gatePos[0] is the place the gate stands at as placed, so
    // a post seen for the first time before its check (borderCrossed false, the gate closed as
    // placed) whose gatePos[0] is (0, 0, 0) gets the gate's local position there. Only the post's
    // copy of the array changes, nothing in the save.
    public static class HelperBorderGate
    {
        // Posts already looked at (instance id); unique within a game session.
        static readonly HashSet<int> seen = new HashSet<int>();

        internal static void Repair(BorderLogic border)
        {
            if (!seen.Add(border.GetInstanceID())) { return; }
            if (border.borderCrossed || border.gate == null || border.gatePos == null || border.gatePos.Length < 2) { return; }
            if (border.gatePos[0] != Vector3.zero) { return; }
            Vector3 closed = border.gate.transform.localPosition;
            if (closed == Vector3.zero) { return; }
            border.gatePos[0] = closed;
            Log(Level.Debug, "Barrier of " + border.name + ": closed position missing in the scene, taken from the gate at " + closed);
        }
    }
}
