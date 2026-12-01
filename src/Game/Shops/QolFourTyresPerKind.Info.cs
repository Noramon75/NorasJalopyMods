namespace NorasJalopyMods
{
    // Catalog entry of QolFourTyresPerKind, compiled into the app and the game (game side: Shops/QolFourTyresPerKind.cs).
    internal static class QolFourTyresPerKindInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.FourTyresPerKind, Name = "Four tyres per kind", Tab = ModTab.QualityOfLife, Category = "Shops",
            Description = "Every market and petrol station offers 4 road, 4 wet, and 4 off-road tyres, all of one hardness per shop.",
            // Applies to what is generated afterwards: the tyres are placed when the shop is stocked.
            Applies = ModApplies.NextGeneration,
        };
    }
}
