namespace NorasJalopyMods
{
    // Catalog entry of QolLaikaDriver, compiled into the app and the game (game side: Car/QolLaikaDriver.cs).
    internal static class QolLaikaDriverInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.LaikaDriver, Name = "Laika driver", Tab = ModTab.QualityOfLife, Category = "Car",
            Description = "Shows a Laika driver in the driver's seat of your car.",
            Help = "off: nobody is shown.\nthird person: shown in the view from behind the car (needs Camera views).\nin the car: shown whenever you sit in the car.",
            Options =
            {
                new ModOption("game", "off", 0, SwitchTone.Off),
                new ModOption("thirdperson", "third person", 1, SwitchTone.Partial),
                new ModOption("seated", "in the car", 2, SwitchTone.On),
            },
            // Applies at the next scene: the figure is seated at the start of the scene.
            Applies = ModApplies.NextScene,
        };
    }
}
