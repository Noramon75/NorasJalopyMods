namespace NorasJalopyMods
{
    // Catalog entry of QolLaikaMorePaints, compiled into the app and the game (game side: LaikaDealer/QolLaikaMorePaints.cs).
    internal static class QolLaikaMorePaintsInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.LaikaMorePaints, Name = "Paints and decals: more per shop", Tab = ModTab.QualityOfLife, Category = "Laika dealer",
            Description = "Every Laika shop offers 2 paints, 2 pearl paints, and 3 decals.",
            // Applies to what is generated afterwards: the catalogue pages are filled when they are built.
            Applies = ModApplies.NextGeneration,
        };
    }
}
