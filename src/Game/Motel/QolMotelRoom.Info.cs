namespace NorasJalopyMods
{
    // Catalog entry of QolMotelRoom, compiled into the app and the game (game side: Motel/QolMotelRoom.cs).
    internal static class QolMotelRoomInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.MotelRoom, Name = "Motel room", Tab = ModTab.QualityOfLife, Category = "Motel",
            Description = "Always assigns the chosen motel room instead of a random one.",
            SwitchWithList = true,
            DefaultOption = "1a",
            // "game" (switch off), then the five rooms in the game's order (QolMotelRoomRules.Rooms).
            Options =
            {
                new ModOption("game", "game"),
                new ModOption("1a", "1A"),
                new ModOption("1b", "1B"),
                new ModOption("2a", "2A"),
                new ModOption("2b", "2B"),
                new ModOption("2c", "2C"),
            },
            // Applies to what is generated afterwards: the room is rolled when the motel is set up.
            Applies = ModApplies.NextGeneration,
        };
    }
}
