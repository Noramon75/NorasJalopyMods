namespace NorasJalopyMods
{
    // Catalog entry of QolNoTipping, compiled into the app and the game (game side: Driving/QolNoTipping.cs).
    internal static class QolNoTippingInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.NoTipping, Name = "Car never tips over", Tab = ModTab.QualityOfLife, Category = "Driving",
            Description = "The car never rolls over in a bend: once it leans more than a few degrees against the road, it leans no further. Speed, acceleration, and steering stay as in the game.",
            Help = "Acts only while a wheel touches the ground, so a car that is already on its side or in the air is left alone. The car still slides when it is steered too hard.",
            Conflicts = { new ModConflict(ModKeys.LessTipping, "Tipping reduced in fast bends holds the car back less firmly; only one of the two can be on.") },
        };
    }
}
