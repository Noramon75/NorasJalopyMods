using static NorasJalopyMods.ModLog;
namespace NorasJalopyMods
{
    // Money never runs out: every change of the wallet ends in Wallet.ChangeMoneyPart2, which adds
    // incomingFunds to totalWealth; with the mod the result is always Amount.
    public static class CheatInfiniteMoney
    {
        public const int Amount = 10000;
        static readonly ModSwitch on = new ModSwitch(ModKeys.InfiniteMoney);

        public static int Add(int wealth, int incoming)
        {
            if (!on.On) { return wealth + incoming; }
            if (incoming != 0) { Log(Level.Info, "Money never runs out: the wallet stays at " + Amount); }
            return Amount;
        }
    }
}
