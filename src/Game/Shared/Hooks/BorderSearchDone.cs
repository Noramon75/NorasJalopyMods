using System;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Prefix of BorderLogic.BannedGoodsSearch, which the boot and the crate search start once they
    // have counted the car's goods, before the fine is announced: Ground search at the border adds
    // what lies around the post, then No border fines clears the counters.
    public static class BorderSearchDone
    {
        public static void Search(BorderLogic border)
        {
            try { BigBorderGroundSearch.Search(border); }
            catch (Exception e) { Log(Level.Error, "Ground search at the border: " + e.Message); }
            CheatNoBorderFines.Search(border);
        }
    }
}
