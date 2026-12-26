namespace NorasJalopyMods
{
    // Catalog entry of QolNoDoubleExtras, compiled into the app and the game (game side: LaikaDealer/QolNoDoubleExtras.cs).
    internal static class QolNoDoubleExtrasInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.NoDoubleExtras, Name = "Extras cannot be bought twice", Tab = ModTab.QualityOfLife, Category = "Laika dealer",
            Description = "Hides extras you have already bought from the Laika shop.",
            // The offers are picked when the catalogue page is built; opening the extras takes out what was bought since.
            Applies = ModApplies.NextGeneration,
        };
    }
}
