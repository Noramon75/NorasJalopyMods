namespace NorasJalopyMods
{
    // Catalog entry of GfxCameraHud, compiled into the app and the game (game side: Car/GfxCameraHud.cs).
    internal static class GfxCameraHudInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.CameraHud, Name = "Camera views: instruments", Tab = ModTab.Graphics, Category = "Car",
            Description = "In the views from outside the car, the car's own instruments are shown in the screen's corners: speedometer and fuel gauge, clock, and the digital dash when it is installed.",
            Help = "On long routes the instruments can shiver slightly. Far from the world's origin the game's positions are only a few millimetres precise, and the instruments are copies placed close in front of the camera.",
            Requires = { ModKeys.ThirdPerson },
            // Built when an outside view is first shown; read every frame.
            Applies = ModApplies.Now,
        };
    }
}
