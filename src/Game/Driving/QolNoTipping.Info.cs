namespace NorasJalopyMods
{
    // Catalog entry of QolNoTipping, compiled into the app and the game (game side: Driving/QolNoTipping.cs).
    internal static class QolNoTippingInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.NoTipping, Name = "Car never tips over", Tab = ModTab.QualityOfLife, Category = "Driving",
            Description = "The car never rolls over in a bend.",
            Help = "The car still slides when it is steered too hard. A car that is already on its side stays there.",
            Conflicts = { new ModConflict(ModKeys.LessTipping, "Tipping reduced in fast bends does the same, only weaker.") },
        };
    }
}
