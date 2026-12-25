namespace NorasJalopyMods
{
    // Catalog entry of FixUncleRoomDoor, compiled into the app and the game (game side: Uncle/FixUncleRoomDoor.cs).
    internal static class FixUncleRoomDoorInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.UncleRoomDoorFix, Name = "Fix: Uncle waits in the lobby with the room open", Tab = ModTab.Fix, Category = "Uncle", Group = FixGroup.World,
            Description = "The uncle goes straight to the motel room when its door is already open as he gets out of the car, instead of waiting in the lobby.",
            // Acts the next time he gets out at a motel.
            Applies = ModApplies.Now,
        };
    }
}
