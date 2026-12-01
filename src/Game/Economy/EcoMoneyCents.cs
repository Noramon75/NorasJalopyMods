using System;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Money with cents (docs/game/economy.md): the wallet is the int Wallet.totalWealth, and the
    // game loses the fraction of a payment in two places (the shop basket and the Laika catalogue
    // order, both truncating "incomingFunds - price"). The mod keeps the cents of the wallet in
    // this class (0..99, beside totalWealth, which stays the whole part), carries the exact
    // remainder through those two payments (Charge), lets the affordability checks count the cents
    // (Funds), shows the wallet note with two decimals (Show), and saves the cents in a key of its
    // own next to moneyAmount (SaveWhole, LoadAndUpdate). The arithmetic is in EcoMoneyCentsRules.
    //
    // The cents exist only while the mod is on: every hook that runs with the mod off sets them to 0,
    // so nothing stale is added when the mod is switched on again after other payments.
    public static class EcoMoneyCents
    {
        // The save key of the cents: the whole amount in cents (whole * 100 + cents), so that a value
        // left from a save made while the mod was off is recognised by its whole part and ignored.
        const string SaveKey = "norasMoneyInCents";
        const string WholeKey = "moneyAmount";

        static readonly ModSwitch on = new ModSwitch(ModKeys.MoneyCents);
        static int cents;

        // The cents of the wallet (debug console: "money" with decimals); 0 while the mod is off.
        internal static int Cents
        {
            get { return on.On ? cents : 0; }
            set { cents = on.On ? Math.Max(0, Math.Min(99, value)) : 0; }
        }

        // The 'sub' of "(int)((float)incomingFunds - price)" (Shop checkout, catalogue order); the
        // game's own conv.i4 follows. Returns the new incomingFunds as a float.
        public static float Charge(float incoming, float price)
        {
            if (!on.On) { cents = 0; return incoming - price; }
            int whole, rest;
            EcoMoneyCentsRules.Pay(cents, price, out whole, out rest);
            Log(Level.Debug, "Money with cents: price " + price + ", cents " + cents + " -> " + rest + ", wallet " + (whole >= 0 ? "+" : "") + whole);
            cents = rest;
            return incoming + whole;
        }

        // The wallet in the affordability checks, in place of "(float)totalWealth".
        public static float Funds(int wealth)
        {
            if (!on.On) { cents = 0; return wealth; }
            return EcoMoneyCentsRules.Funds(wealth, cents);
        }

        // Replaces the call of ReturnMoney at the end of Wallet.ChangeMoneyPart2, which has set the
        // note's text and which this hook then calls itself.
        public static void Show(Wallet wallet)
        {
            try
            {
                if (!on.On) { cents = 0; }
                else if (wallet.totalWealth > 0 || (wallet.totalWealth == 0 && cents > 0))
                {
                    ((TextMesh)wallet.moneyText.GetComponent(typeof(TextMesh))).text = EcoMoneyCentsRules.Text(wallet.totalWealth, cents);
                    // The game hides the note at 0; with cents left it stays.
                    if (wallet.totalWealth == 0)
                    {
                        wallet.noteObj.SetActive(true);
                        wallet.moneyText.SetActive(true);
                    }
                }
            }
            catch (Exception e) { Log(Level.Error, "Money with cents: showing the wallet failed: " + e.Message); }
            wallet.ReturnMoney();
        }

        // Replaces ES2.Save(totalWealth, "moneyAmount") in mainMenu.SaveData.
        public static void SaveWhole(int whole, string key)
        {
            ES2.Save(whole, key);
            try
            {
                if (on.On) { ES2.Save(EcoMoneyCentsRules.Encode(whole, cents), SaveKey); }
                else if (ES2.Exists(SaveKey)) { ES2.Delete(SaveKey); }
            }
            catch (Exception e) { Log(Level.Error, "Money with cents: saving the cents failed: " + e.Message); }
        }

        // Replaces the call of Wallet.UpdateWealth at the end of mainMenu.LoadPlayerDetails (every
        // start of the game scene, new game or loaded save), after totalWealth was loaded.
        public static void LoadAndUpdate(Wallet wallet)
        {
            cents = 0;
            try
            {
                if (on.On && ES2.Exists(WholeKey) && ES2.Exists(SaveKey))
                {
                    cents = EcoMoneyCentsRules.Decode(ES2.Load<int>(SaveKey), wallet.totalWealth);
                }
            }
            catch (Exception e) { Log(Level.Error, "Money with cents: loading the cents failed: " + e.Message); }
            wallet.UpdateWealth();
        }
    }
}
