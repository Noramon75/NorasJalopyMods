namespace NorasJalopyMods
{
    // No border fines.
    // Fines: driving fines collect in CarLogic.penaltyFare (+10 per red light or collision with a
    // car) and are charged at the border (DrivingFine); found goods (banned trade goods and unpaid
    // items, counted in PerformBootSearch/PerformCrateSearch) are charged in BannedGoodsSearch at
    // 10 each.
    public static class CheatNoBorderFines
    {
        static bool? noFines;

        static bool NoFines
        {
            get
            {
                if (noFines == null) { noFines = Settings.On(ModKeys.NoBorderFines); }
                return noFines.Value;
            }
        }

        // New value of CarLogic.penaltyFare after a driving offence.
        public static int Penalty(int fare)
        {
            if (!NoFines) { return fare; }
            Messages.Log(ModKeys.NoBorderFines + ".Driving", "No border fines: driving fine dropped");
            return 0;
        }

        // Start of BorderLogic.BannedGoodsSearch (after the boot or crate search): nothing to charge.
        // Found items are still taken away like in the game.
        public static void Search(BorderLogic border)
        {
            if (!NoFines || (object)border == null || border.bannedGoodsFound + border.stolenGoodsFound == 0) { return; }
            Messages.Log(ModKeys.NoBorderFines, "No border fines: fine for " + (border.bannedGoodsFound + border.stolenGoodsFound) + " item(s) dropped");
            border.bannedGoodsFound = 0;
            border.stolenGoodsFound = 0;
        }

    }
}
