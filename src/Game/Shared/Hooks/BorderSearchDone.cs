using System;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Prefix of BorderLogic.BannedGoodsSearch, which the boot and the crate search start once they
    // have counted the car's goods, before the fine is announced: Fix: Border search checks every
    // slot size adds what the boot search misses in the car, Border search includes the ground what lies
    // around the post, then Fines are nullified clears the counters.
    public static class BorderSearchDone
    {
        public static void Search(BorderLogic border)
        {
            try { FixBorderEverySlot.Search(border); }
            catch (Exception e) { Log(Level.Error, "Border search, every slot size: " + e.Message); }
            try { BigBorderGroundSearch.Search(border); }
            catch (Exception e) { Log(Level.Error, "Border search includes the ground: " + e.Message); }
            CheatNoBorderFines.Search(border);
        }
    }
}
