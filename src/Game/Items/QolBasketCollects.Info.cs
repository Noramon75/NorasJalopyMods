namespace NorasJalopyMods
{
    // Catalog entry of QolBasketCollects, compiled into the app and the game (game side: Items/QolBasketCollects.cs).
    internal static class QolBasketCollectsInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.BasketCollects, Name = "Basket collects", Tab = ModTab.QualityOfLife, Category = "Items", Warning = true,
            WarningText = "Moves items between your hands in a new way; an item may end up in an unexpected hand.",
            Description = "Clicking an item while you carry a basket puts it straight into the basket; one hand must be free.",
            Help = "Works with the shop basket and other containers you carry. If the item does not fit, you pick it up as usual.\n\nThe car key, passport, wallet, wheels, and the car jack never go into a basket.",
        };
    }
}
