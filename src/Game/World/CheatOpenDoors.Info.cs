namespace NorasJalopyMods
{
    // Catalog entry of CheatOpenDoors, compiled into the app and the game (game side: World/CheatOpenDoors.cs).
    internal static class CheatOpenDoorsInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.OpenDoors, Name = "Open all doors", Tab = ModTab.Cheats, Category = "World access", Warning = true,
            WarningText = "Doors without a built interior may lead into unfinished areas.",
            Description = "Allows locked doors to be opened without a key.",
        };
    }
}
