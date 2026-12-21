namespace NorasJalopyMods
{
    // Catalog entry of QolAutoIgnition, compiled into the app and the game (game side: Car/QolAutoIgnition.cs).
    internal static class QolAutoIgnitionInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.AutoIgnition, Name = "Engine starts when accelerating", Tab = ModTab.QualityOfLife, Category = "Car",
            Description = "In the driver's seat with the key inserted, holding accelerate or reverse starts the engine and drives off.",
            Help = "Holding accelerate or reverse cranks the engine like holding the ignition key; battery, fuel, and parts decide as in the game whether it starts. After a failed start, press again. Once the engine runs with the key still held, the handbrake is released as with a click on the steering wheel. Gamepads are not covered.",
        };
    }
}
