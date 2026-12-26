using static NorasJalopyMods.ModLog;
namespace NorasJalopyMods
{
    // Fines are nullified.
    // Fines: driving fines collect in CarLogic.penaltyFare (+10 per red light or collision with a
    // car) and are charged at the border (DrivingFine); found goods (banned trade goods and unpaid
    // items, counted in PerformBootSearch/PerformCrateSearch) are charged in BannedGoodsSearch at
    // 10 each.
    public static class CheatNoBorderFines
    {
        static readonly ModSwitch noFines = new ModSwitch(ModKeys.NoBorderFines);

        static bool NoFines
        {
            get
            {
                return noFines.On;
            }
        }

        // New value of CarLogic.penaltyFare after a driving offence.
        public static int Penalty(int fare)
        {
            if (!NoFines) { return fare; }
            Log(Level.Info, "Fines are nullified: driving fine dropped");
            return 0;
        }

        // From BorderSearchDone, the start of BorderLogic.BannedGoodsSearch (after the boot or crate
        // search and the ground search): nothing to charge. Found items are still taken away like in the game.
        internal static void Search(BorderLogic border)
        {
            if (!NoFines || (object)border == null || border.bannedGoodsFound + border.stolenGoodsFound == 0) { return; }
            Log(Level.Info, "Fines are nullified: fine for " + (border.bannedGoodsFound + border.stolenGoodsFound) + " item(s) dropped");
            border.bannedGoodsFound = 0;
            border.stolenGoodsFound = 0;
        }

    }
}
