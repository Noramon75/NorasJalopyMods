namespace NorasJalopyMods
{
    // Price info: the patched notepad text in DragRigidbody appends Suffix(pickup, buy) to the buy
    // and sell value of trade goods. Rating: PriceRating (shared with the app-side tests).
    public static class PriceInfo
    {
        static bool? on;

        public static string Suffix(ObjectPickup pickup, bool buy)
        {
            if (on == null) { on = Settings.On(ModKeys.PriceInfo); }
            // Reference comparison: UnityEngine.Object's == is an engine call.
            if (!on.Value || (object)pickup == null || !pickup.isTradeGood) { return ""; }
            return PriceRating.Suffix(pickup.supplyNumber, buy ? pickup.buyValue : pickup.sellValue, buy);
        }
    }
}
