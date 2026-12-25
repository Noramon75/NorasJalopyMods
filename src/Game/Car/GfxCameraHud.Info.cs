namespace NorasJalopyMods
{
    // Catalog entry of GfxCameraHud, compiled into the app and the game (game side: Car/GfxCameraHud.cs).
    internal static class GfxCameraHudInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.CameraHud, Name = "Camera views: instruments", Tab = ModTab.Graphics, Category = "Car",
            Description = "In exterior cameras, the speedometer, fuel gauge, digital dashboard (when installed), and a clock are shown.",
            Warning = true, WarningText = "On long routes the instruments can shiver slightly.",
            Requires = { ModKeys.ThirdPerson },
            // Built when an outside view is first shown; read every frame.
            Applies = ModApplies.Now,
        };
    }
}
