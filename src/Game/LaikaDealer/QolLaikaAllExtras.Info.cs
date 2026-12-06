namespace NorasJalopyMods
{
    // Catalog entry of QolLaikaAllExtras, compiled into the app and the game (game side: LaikaDealer/QolLaikaAllExtras.cs).
    internal static class QolLaikaAllExtrasInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.LaikaAllExtras, Name = "All extras in every Laika shop", Tab = ModTab.QualityOfLife, Category = "Laika dealer",
            Description = "Every Laika shop stocks all 7 extras.",
            // Applies to what is generated afterwards: the catalogue pages are filled when they are built.
            Applies = ModApplies.NextGeneration,
        };
    }
}
