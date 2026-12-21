using static NorasJalopyMods.ModLog;
namespace NorasJalopyMods
{
    // Stolen goods are ignored: unpaid items found by the boot and crate search.
    public static class CheatIgnoreStolenGoods
    {
        static readonly ModSwitch ignoreStolen = new ModSwitch(ModKeys.IgnoreStolenGoods);

        // ObjectPickup.isPurchased as the boot and crate search read it: an unpaid item that is not
        // a trade good is stolen; with Stolen goods are ignored every item counts as paid there.
        public static bool Purchased(bool paid)
        {
            if (paid) { return true; }
            if (!ignoreStolen.On) { return false; }
            Log(Level.Info, "Stolen goods are ignored: the search ignored an unpaid item");
            return true;
        }
    }
}
