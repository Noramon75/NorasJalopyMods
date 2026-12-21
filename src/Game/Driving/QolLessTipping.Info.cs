namespace NorasJalopyMods
{
    // Catalog entry of QolLessTipping, compiled into the app and the game (game side: Driving/QolLessTipping.cs).
    internal static class QolLessTippingInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.LessTipping, Name = "Tipping reduced in fast bends", Tab = ModTab.QualityOfLife, Category = "Driving",
            Description = "The car rolls over less easily: once it leans more than a few degrees against the road, it is held back about its long axis. Speed, acceleration, and steering stay as in the game.",
        };
    }
}
