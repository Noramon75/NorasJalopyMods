namespace NorasJalopyMods
{
    // Catalog entry of QolDoorIcons, compiled into the app and the game (game side: World/QolDoorIcons.cs).
    internal static class QolDoorIconsInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.DoorIcons, Name = "Door icons", Tab = ModTab.QualityOfLife, Category = "World",
            Description = "Marks openable doors with an exit sign. Also marks locked doors when Doors open without a key is on.",
            // Applies at the next scene: icons already shown stay until the next scene when switched off.
            Applies = ModApplies.NextScene,
        };
    }
}
