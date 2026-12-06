namespace NorasJalopyMods
{
    // Catalog entry of FixCarburettorPurist, compiled into the app and the game (game side: Car/FixCarburettorPurist.cs).
    internal static class FixCarburettorPuristInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.CarburettorPuristFix, Name = "Fix: Original carburettor in the save", Tab = ModTab.Fix, Category = "Car", Group = FixGroup.Save,
            Description = "The carburettor keeps whether it is the car's original part after loading, as the other parts do; this counts for the Purist achievement.",
            // Read when the parts are loaded.
            Applies = ModApplies.Now,
        };
    }
}
