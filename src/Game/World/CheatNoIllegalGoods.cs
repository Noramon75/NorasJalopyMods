using static NorasJalopyMods.ModLog;
namespace NorasJalopyMods
{
    // No illegal goods: BorderLogic.bannedNumber is the banned trade good (supplyNumber 0..5) of
    // this border; the boot and crate searches compare each good with it, and the border shows its
    // sign.
    public static class CheatNoIllegalGoods
    {
        static bool? noIllegal;

        static bool NoIllegal
        {
            get
            {
                if (noIllegal == null) { noIllegal = Settings.On(ModKeys.NoIllegalGoods); }
                return noIllegal.Value;
            }
        }

        // bannedNumber in the comparisons of the boot and crate search: -1 matches no good.
        public static int BannedNumber(int number)
        {
            if (!NoIllegal) { return number; }
            Log(Level.Info, "No illegal goods: nothing is banned at this border");
            return -1;
        }

        // Replaces border.SpawnSignage() (the sign with the banned good) in the border's start.
        public static void Signage(BorderLogic border)
        {
            if (!NoIllegal) { border.SpawnSignage(); }
        }
    }
}
