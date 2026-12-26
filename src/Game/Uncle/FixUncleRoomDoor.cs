using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Fix: Uncle waits in the lobby with the room open (key UncleRoomDoorFix), docs/game/uncle.md.
    // Only opening the room's door sends him to the room (EnvironmentDoors.Trigger sets his
    // AIFollow.target). When he gets out of the car, UncleLogic.UncleToMotelLobby sets the lobby as
    // his target without looking at the door, so with the room rented and opened before that he
    // waits in the lobby until the door is closed and opened again.
    public static class FixUncleRoomDoor
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.UncleRoomDoorFix);

        // Replaces the read of MotelLogic.lobbyNode in UncleToMotelLobby.
        public static Transform Target(MotelLogic motel)
        {
            if (!on.On) { return motel.lobbyNode; }
            int room = motel.roomNumber;
            if (motel.roomDoors == null || room < 0 || room >= motel.roomDoors.Length || room >= motel.roomNodes.Length || motel.roomDoors[room] == null) { return motel.lobbyNode; }
            EnvironmentDoors door = motel.roomDoors[room].GetComponent(typeof(EnvironmentDoors)) as EnvironmentDoors;
            if (door == null || !door.open) { return motel.lobbyNode; }
            Log(Level.Debug, "uncle: the door of room " + room + " is open, he goes there");
            return motel.roomNodes[room];
        }
    }
}
