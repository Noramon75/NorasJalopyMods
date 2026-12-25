namespace NorasJalopyMods
{
    // Catalog entry of QolNoDoubleExtras, compiled into the app and the game (game side: LaikaDealer/QolNoDoubleExtras.cs).
    internal static class QolNoDoubleExtrasInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.NoDoubleExtras, Name = "Extras cannot be bought twice", Tab = ModTab.QualityOfLife, Category = "Laika dealer",
            Description = "Hides extras you have installed from the Laika shop.",
            // Applies to what is generated afterwards: the catalogue pages are filled when they are built.
            Applies = ModApplies.NextGeneration,
        };
    }
}
