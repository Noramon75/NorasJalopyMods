namespace NorasJalopyMods
{
    // Catalog entry of QolLaikaDriver, compiled into the app and the game (game side: Car/QolLaikaDriver.cs).
    internal static class QolLaikaDriverInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.LaikaDriver, Name = "Laika driver", Tab = ModTab.QualityOfLife, Category = "Car",
            Description = "Shows a Laika driver in the driver's seat of your car.",
            Help = "off: as in the game, nobody is shown.\nthird person: the driver is shown while you sit in the car with the third-person view on (needs Third-person view).\nin the car: the driver is shown whenever you sit in the car.\n\nWhile driving his hands are on the steering wheel, otherwise in his lap.",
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
