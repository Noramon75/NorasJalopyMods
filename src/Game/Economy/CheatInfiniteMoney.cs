using static NorasJalopyMods.ModLog;
namespace NorasJalopyMods
{
    // Infinite money: every change of the wallet ends in Wallet.ChangeMoneyPart2, which adds
    // incomingFunds to totalWealth; with the mod the result is always Amount.
    public static class CheatInfiniteMoney
    {
        public const int Amount = 10000;
        static bool? on;

        public static int Add(int wealth, int incoming)
        {
            if (on == null) { on = Settings.On(ModKeys.InfiniteMoney); }
            if (!on.Value) { return wealth + incoming; }
            if (incoming != 0) { Log(Level.Info, "Infinite money: the wallet stays at " + Amount); }
            return Amount;
        }
    }
}
