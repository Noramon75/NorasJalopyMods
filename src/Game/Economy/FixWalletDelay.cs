using UnityEngine;

namespace NorasJalopyMods
{
    // Fix: Money after quick purchases (key WalletDelayFix). A payment changes the wallet in two
    // steps: the shop (or the clipboard, the motel, the catalogue) writes the price into
    // Wallet.incomingFunds and calls UpdateWealth, which starts the wallet note's 0.75 s tween
    // (Wallet.ChangeMoney), and only when the tween ends does ChangeMoneyPart2 add incomingFunds to
    // totalWealth. Every affordability check reads totalWealth, so until then it still holds the
    // money that is already spent: two purchases within that time are both allowed and can take
    // the wallet below zero (docs/game/economy.md). With the fix the payment is added to
    // totalWealth (and Director.totalWealth, the copy the fuel pump reads) when ChangeMoney starts,
    // so the next check sees it; ChangeMoneyPart2 then adds 0 and only shows the note.
    //
    // Money with cents keeps its cents beside totalWealth and takes them over at the end of
    // ChangeMoneyPart2 (EcoMoneyCents.Show); they are taken over together with the whole part
    // (EcoMoneyCents.Settle). Money never runs out sets the wallet to a fixed amount there, so the early
    // add is left to it.
    public static class FixWalletDelay
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.WalletDelayFix);

        // Prefix of Wallet.ChangeMoney.
        public static void Settle(Wallet wallet)
        {
            if (!on.On || wallet == null || Settings.On(ModKeys.InfiniteMoney)) { return; }
            wallet.totalWealth += wallet.incomingFunds;
            wallet.incomingFunds = 0;
            EcoMoneyCents.Settle();
            if (wallet.director == null) { return; }
            Director director = wallet.director.GetComponent(typeof(Director)) as Director;
            if (director != null) { director.totalWealth = wallet.totalWealth; }
        }
    }
}
