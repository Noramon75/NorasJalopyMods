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

        // The on-screen note when the use of an unpaid item is refused (Fix: Unpaid oil, petrol,
        // and water usable; the repair kit, which the game refuses itself, while that fix is on;
        // Unpaid crowbar unusable; Unpaid jack unusable).
        internal const string Note = "Pay for it first.";

        // Seconds in which a further refusal shows no second note (a held button or repeated
        // clicks refuse again and again).
        internal const float NoteGap = 3f;

        // Whether a refusal at now shows the note, the last one having been shown at last (a
        // negative value: never).
        public static bool ShowsNote(float now, float last)
        {
            return last < 0f || now - last >= NoteGap || now < last;
        }
    }
}
