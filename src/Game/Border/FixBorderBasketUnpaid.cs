namespace NorasJalopyMods
{
    // Fix: Unpaid items in baskets in the border search (key BorderBasketUnpaidFix).
    // BorderLogic.PerformBootSearch looks at an item in a single slot like this: a trade good is
    // taken when it is banned, any other item when it is unpaid (isPurchased false: stolen). In the
    // loops over the goods inside a basket in the boot and on the roof rack the unpaid test stands
    // inside the trade-good branch instead (as the "else" of the banned test), so an item that is not
    // a trade good, such as a bottle of oil, passes unchecked however unpaid it is (docs/game/border.md).
    // With the fix the item that is not a trade good is tested for being unpaid, as in a single slot,
    // by the game's own code: the patched jump into the trade-good branch goes to the unpaid test.
    // The tests of trade goods are not changed.
    public static class FixBorderBasketUnpaid
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.BorderBasketUnpaidFix);

        // Whether a basket item that is not a trade good goes to the unpaid test.
        public static bool On() { return on.On; }
    }
}
