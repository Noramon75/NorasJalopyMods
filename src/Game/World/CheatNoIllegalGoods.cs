using static NorasJalopyMods.ModLog;
namespace NorasJalopyMods
{
    // Goods never banned: BorderLogic.bannedNumber is the banned trade good (supplyNumber 0..5) of
    // this border; the boot and crate searches compare each good with it, and the border shows its
    // sign.
    public static class CheatNoIllegalGoods
    {
        static readonly ModSwitch noIllegal = new ModSwitch(ModKeys.NoIllegalGoods);

        static bool NoIllegal
        {
            get
            {
                return noIllegal.On;
            }
        }

        // bannedNumber in the comparisons of the boot and crate search: -1 matches no good.
        public static int BannedNumber(int number)
        {
            if (!NoIllegal) { return number; }
            Log(Level.Info, "Goods never banned: nothing is banned at this border");
            return -1;
        }

        // Replaces border.SpawnSignage() (the sign with the banned good) in the border's start.
        public static void Signage(BorderLogic border)
        {
            if (!NoIllegal) { border.SpawnSignage(); }
        }
    }
}
