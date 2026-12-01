using static NorasJalopyMods.ModLog;
namespace NorasJalopyMods
{
    // Ignore stolen goods: unpaid items found by the boot and crate search.
    public static class CheatIgnoreStolenGoods
    {
        static readonly ModSwitch ignoreStolen = new ModSwitch(ModKeys.IgnoreStolenGoods);

        // ObjectPickup.isPurchased as the boot and crate search read it: an unpaid item that is not
        // a trade good is stolen; with Ignore stolen goods every item counts as paid there.
        public static bool Purchased(bool paid)
        {
            if (paid) { return true; }
            if (!ignoreStolen.On) { return false; }
            Log(Level.Info, "Ignore stolen goods: the search ignored an unpaid item");
            return true;
        }
    }
}
