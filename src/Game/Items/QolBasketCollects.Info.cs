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
            Help = "Works with the shop basket and other carried containers with their own storage, in any hand. One hand must be free: the item passes through it on its way into the basket.\n\nWith several baskets the item goes into the first one in hand order that has room, where the game puts it when you place it yourself. If it fits in none, you pick it up as usual. Items lying in a basket you carry are taken out as usual. The car key, passport, wallet, wheels, and the car jack never go into a basket.",
        };
    }
}
