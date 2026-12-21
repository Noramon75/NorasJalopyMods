namespace NorasJalopyMods
{
    // Catalog entry of QolLaikaMorePaints, compiled into the app and the game (game side: LaikaDealer/QolLaikaMorePaints.cs).
    internal static class QolLaikaMorePaintsInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.LaikaMorePaints, Name = "Paints and decals: more per shop", Tab = ModTab.QualityOfLife, Category = "Laika dealer",
            Description = "Every Laika shop offers 2 paints, 2 pearl paints, and 3 decals.",
            Help = "The paints and decals page of the Laika catalogue shows 7 offers instead of 4, always in this order:\n\nSlots 1-2\tpaints: colour the part you spray\nSlots 3-4\tpearl paints: change only the shine of the part, its colour stays\nSlots 5-7\tdecals: stickers for the car\n\nThe offers are drawn at random from all paints and decals of the game.",
            // Applies to what is generated afterwards: the catalogue pages are filled when they are built.
            Applies = ModApplies.NextGeneration,
        };
    }
}
