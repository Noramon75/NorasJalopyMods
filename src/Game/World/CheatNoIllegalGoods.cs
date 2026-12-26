using static NorasJalopyMods.ModLog;
namespace NorasJalopyMods
{
    // Goods never banned: BorderLogic.bannedNumber is the banned trade good (supplyNumber 0..5) of
    // this border; the boot and crate searches compare each good with it, and the border shows its
    // sign.
    public static class CheatNoIllegalGoods
    {
        static readonly ModSwitch noIllegal = new ModSwitch(ModKeys.NoIllegalGoods);

        internal static bool NoIllegal
        {
            get
            {
                return noIllegal.On;
            }
        }

        // The compares of the boot and crate search (good.supplyNumber with bannedNumber): whether
        // the good is banned at this post. None with Goods never banned; in Hard+ also the post's second
        // good (BigHardMode.SecondBannedGood).
        public static bool IsBanned(int supplyNumber, int bannedNumber, BorderLogic border)
        {
            if (NoIllegal)
            {
                Log(Level.Info, "Goods never banned: nothing is banned at this border");
                return false;
            }
            if (supplyNumber == bannedNumber) { return true; }
            int second = BigHardMode.SecondBannedGood(border);
            return second >= 0 && supplyNumber == second;
        }

        // Replaces border.SpawnSignage() (the sign with the banned good) in the border's start; Hard+
        // shows the second good's sign too (BigHardMode.SecondSign).
        public static void Signage(BorderLogic border)
        {
            if (NoIllegal) { return; }
            border.SpawnSignage();
            BigHardMode.SecondSign(border);
        }
    }
}
