namespace NorasJalopyMods
{
    // Catalog entry of QolNoHandbrakeStoppie, compiled into the app and the game (game side: Driving/QolNoHandbrakeStoppie.cs).
    internal static class QolNoHandbrakeStoppieInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.NoHandbrakeStoppie, Name = "Handbrake does not tip the car", Tab = ModTab.QualityOfLife, Category = "Driving",
            Description = "Pulling the handbrake at speed no longer tips the car onto its nose or over: while it stops, it is held level with the road. The stop itself stays as in the game.",
        };
    }
}
