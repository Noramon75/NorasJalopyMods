namespace NorasJalopyMods
{
    // The rule Unpaid crowbar unusable and Unpaid jack unusable share (HardUnpaidCrowbar,
    // HardUnpaidJack): a shop item that is not paid for yet cannot be used.
    internal static class HelperUnpaidToolRules
    {
        // Whether the use of the item is refused: the mod is on, the item has an ObjectPickup, and
        // its isPurchased flag is false. An item without an ObjectPickup is never refused.
        public static bool Refuses(bool on, bool hasPickup, bool purchased)
        {
            return on && hasPickup && !purchased;
        }
    }
}
