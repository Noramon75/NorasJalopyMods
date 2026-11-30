using static NorasJalopyMods.ModLog;
namespace NorasJalopyMods
{
    // Stolen goods stay (key NoKarma): the karma roll when saving.
    public static class CheatNoKarma
    {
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
            Log(Level.Info, "Stolen goods stay: no junk swap while saving");
        }
    }
}
