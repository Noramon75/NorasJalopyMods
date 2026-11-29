namespace NorasJalopyMods
{
    // No border fines and No illegal goods.
    // Fines: driving fines collect in CarLogic.penaltyFare (+10 per red light or collision with a
    // car) and are charged at the border (DrivingFine); found goods (banned trade goods and unpaid
    // items, counted in PerformBootSearch/PerformCrateSearch) are charged in BannedGoodsSearch at
    // 10 each. Banned goods: BorderLogic.bannedNumber is the banned trade good (supplyNumber 0..5)
    // of this border; the searches compare each good with it, and the border shows its sign.
    public static class Border
    {
        static bool? noFines;
        static bool? noIllegal;
        static bool? ignoreStolen;
        static bool? noKarma;

        // Replaces the call mainMenu.SavingStolenGoods() in mainMenu.SaveInventory (every save, so
        // also when sleeping). The game adds up the value of unpaid items in the boot and roof
        // inventories and rolls (up to 10: 10 %, up to 25: 40 %, up to 50: 80 %, above: 100 %); on a
        // hit it replaces both inventories with junk and saves savedStolenGoods, so opening the boot
        // later gives the achievement "Garbage Cannot". With the cheat on the method is not called:
        // the goods stay, savedStolenGoods is not written.
        public static void SavingStolenGoods(mainMenu menu)
        {
            if (noKarma == null) { noKarma = Settings.On(ModKeys.NoKarma); }
            if (!noKarma.Value) { menu.SavingStolenGoods(); return; }
            Messages.Show(ModKeys.NoKarma, "Stolen goods stay: no junk swap while saving");
        }

        // ObjectPickup.isPurchased as the boot and crate search read it: an unpaid item that is not
        // a trade good is stolen; with Ignore stolen goods every item counts as paid there.
        public static bool Purchased(bool paid)
        {
            if (paid) { return true; }
            if (ignoreStolen == null) { ignoreStolen = Settings.On(ModKeys.IgnoreStolenGoods); }
            if (!ignoreStolen.Value) { return false; }
            Messages.Show(ModKeys.IgnoreStolenGoods, "Ignore stolen goods: the search ignored an unpaid item");
            return true;
        }

        static bool NoFines
        {
            get
            {
                if (noFines == null) { noFines = Settings.On(ModKeys.NoBorderFines); }
                return noFines.Value;
            }
        }

        static bool NoIllegal
        {
            get
            {
                if (noIllegal == null) { noIllegal = Settings.On(ModKeys.NoIllegalGoods); }
                return noIllegal.Value;
            }
        }

        // New value of CarLogic.penaltyFare after a driving offence.
        public static int Penalty(int fare)
        {
            if (!NoFines) { return fare; }
            Messages.Show(ModKeys.NoBorderFines + ".Driving", "No border fines: driving fine dropped");
            return 0;
        }

        // Start of BorderLogic.BannedGoodsSearch (after the boot or crate search): nothing to charge.
        // Found items are still taken away like in the game.
        public static void Search(BorderLogic border)
        {
            if (!NoFines || (object)border == null || border.bannedGoodsFound + border.stolenGoodsFound == 0) { return; }
            Messages.Show(ModKeys.NoBorderFines, "No border fines: fine for " + (border.bannedGoodsFound + border.stolenGoodsFound) + " item(s) dropped");
            border.bannedGoodsFound = 0;
            border.stolenGoodsFound = 0;
        }

        // bannedNumber in the comparisons of the boot and crate search: -1 matches no good.
        public static int BannedNumber(int number)
        {
            if (!NoIllegal) { return number; }
            Messages.Show(ModKeys.NoIllegalGoods, "No illegal goods: nothing is banned at this border");
            return -1;
        }

        // Replaces border.SpawnSignage() (the sign with the banned good) in the border's start.
        public static void Signage(BorderLogic border)
        {
            if (!NoIllegal) { border.SpawnSignage(); }
        }
    }
}
