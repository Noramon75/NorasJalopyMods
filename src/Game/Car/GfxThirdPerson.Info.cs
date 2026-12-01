namespace NorasJalopyMods
{
    // Catalog entry of GfxThirdPerson, compiled into the app and the game (game side: Car/GfxThirdPerson.cs).
    internal static class GfxThirdPersonInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.ThirdPerson, Name = "Camera views", Tab = ModTab.Graphics, Category = "Car", Warning = true,
            WarningText = "The camera may clip into walls or trees. The mouse still aims from the driver's seat.",
            Description = "Press V in the car to switch between the driver's view, a camera behind the car, and a bumper view at the front number plate.",
            Applies = ModApplies.NextScene,
        };
    }
}
