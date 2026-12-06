namespace NorasJalopyMods
{
    // Catalog entry of QolMirrorPosition, compiled into the app and the game (game side: Car/QolMirrorPosition.cs).
    internal static class QolMirrorPositionInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.MirrorPosition, Name = "Wing mirror position", Tab = ModTab.QualityOfLife, Category = "Car",
            Description = "Sets the wing mirror to its second position when loading the game.",
            // Applies at the next scene: the wing mirror is set when the car is loaded (MirrorLogic.Start).
            Applies = ModApplies.NextScene,
        };
    }
}
