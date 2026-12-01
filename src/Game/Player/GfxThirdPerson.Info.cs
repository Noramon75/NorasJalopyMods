namespace NorasJalopyMods
{
    // Catalog entry of GfxThirdPerson, compiled into the app and the game (game side: Player/GfxThirdPerson.cs).
    internal static class GfxThirdPersonInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.ThirdPerson, Name = "Third-person view", Tab = ModTab.Graphics, Category = "Camera & visibility", Warning = true,
            WarningText = "The camera may clip into walls or trees. The mouse still aims from the driver's seat.",
            Description = "Press V in the car to switch between the driver's view and a camera behind the car.",
            Applies = ModApplies.NextScene,
        };
    }
}
