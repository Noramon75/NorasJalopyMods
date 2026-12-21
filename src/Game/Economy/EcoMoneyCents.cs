using System;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Money with cents (docs/game/economy.md): the wallet is the int Wallet.totalWealth, and the
    // game loses the fraction of a payment in two places (the shop basket and the Laika catalogue
    // order, both truncating "incomingFunds - price"). The mod keeps the cents of the wallet in
    // this class (0..99, beside totalWealth, which stays the whole part), carries the exact
    // remainder through those two payments (Charge, taken over with the whole part in Show), lets
    // the affordability checks count the cents (Funds), shows the wallet note with two decimals
    // in a smaller text (Show, Size; a debt in red, Tint), and saves the cents in a key of its own next to moneyAmount
    // (SaveWhole, LoadAndUpdate). The arithmetic is in EcoMoneyCentsRules.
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
        // The cents after a payment, taken over at the end of Wallet.ChangeMoneyPart2 (Show), where
        // the game adds the whole part (incomingFunds) after the note's 0.75 s animation; until then
        // the checks and a save see the old whole part with the old cents.
        static bool pending;
        static int pendingCents;

        // The cents of the wallet (debug console: "money" with decimals); 0 while the mod is off.
        internal static int Cents
        {
            get { return on.On ? cents : 0; }
            set { cents = on.On ? Math.Max(0, Math.Min(99, value)) : 0; pending = false; }
        }

        // The 'sub' of "(int)((float)incomingFunds - price)" (Shop checkout, catalogue order); the
        // game's own conv.i4 follows. Returns the new incomingFunds as a float.
        public static float Charge(float incoming, float price)
        {
            if (!on.On) { cents = 0; pending = false; return incoming - price; }
            // A second payment before the wallet took over the first one goes on from its cents, as
            // its whole units go on from incomingFunds.
            int from = pending ? pendingCents : cents;
            int whole, rest;
            EcoMoneyCentsRules.Pay(from, price, out whole, out rest);
            Log(Level.Debug, "Money with cents: price " + price + ", cents " + from + " -> " + rest + ", wallet " + (whole >= 0 ? "+" : "") + whole);
            pendingCents = rest;
            pending = true;
            return incoming + whole;
        }

        // Takes the cents of a payment over at once, with the whole part (Fix: Money after quick
        // purchases adds incomingFunds when the payment starts, not when the note's tween ends).
        internal static void Settle()
        {
            if (pending) { cents = pendingCents; pending = false; }
        }

        // The wallet in the affordability checks, in place of "(float)totalWealth".
        public static float Funds(int wealth)
        {
            if (!on.On) { cents = 0; return wealth; }
            return EcoMoneyCentsRules.Funds(wealth, cents);
        }

        // Replaces the call of ReturnMoney at the end of Wallet.ChangeMoneyPart2, which has added
        // incomingFunds and set the note's text, and which this hook then calls itself. Below 0 (a
        // debt) the game sets no text and leaves the note as it was, so the
        // mod shows the amount itself, on one note, in red.
        public static void Show(Wallet wallet)
        {
            try
            {
                if (pending) { cents = pendingCents; pending = false; }
                var text = (TextMesh)wallet.moneyText.GetComponent(typeof(TextMesh));
                Size(text);
                bool debt = on.On && wallet.totalWealth < 0;
                Tint(text, debt);
                if (!on.On) { cents = 0; }
                else if (wallet.totalWealth != 0 || cents > 0)
                {
                    text.text = EcoMoneyCentsRules.Text(wallet.totalWealth, cents);
                    // The game hides the note at 0; with cents left it stays. Below 0 it leaves the
                    // note and the extra notes of a small amount as they were.
                    if (wallet.totalWealth <= 0)
                    {
                        wallet.noteObj.SetActive(true);
                        wallet.moneyText.SetActive(true);
                    }
                    if (debt)
                    {
                        wallet.note2.SetActive(false);
                        wallet.note3.SetActive(false);
                        wallet.note4.SetActive(false);
                    }
                }
            }
            catch (Exception e) { Log(Level.Error, "Money with cents: showing the wallet failed: " + e.Message); }
            wallet.ReturnMoney();
        }

        // The note's text a quarter smaller while the mod is on, so the longer amount with its
        // decimals stays on the note; the game's size again with the mod off. The size is kept per
        // text object (the wallet is built anew with every scene).
        const float TextScale = 0.75f;
        static TextMesh sized;
        static float gameSize;

        static void Size(TextMesh text)
        {
            if (text == null) { return; }
            if (!ReferenceEquals(text, sized))
            {
                sized = text;
                gameSize = text.characterSize;
            }
            text.characterSize = on.On ? gameSize * TextScale : gameSize;
        }

        // The note's text red for a debt, the game's colour otherwise; kept per text object like the
        // size. The note's font material does not use the text's vertex colour (TextMesh.color), so
        // the colour of the text's own material instance is set.
        static readonly Color DebtColour = new Color(0.75f, 0f, 0f);
        static TextMesh tinted;
        static Material tintedMaterial;
        static Color gameColour;

        static void Tint(TextMesh text, bool debt)
        {
            if (text == null || text.renderer == null) { return; }
            if (!ReferenceEquals(text, tinted))
            {
                tinted = text;
                tintedMaterial = text.renderer.material;
                bool colour = tintedMaterial != null && tintedMaterial.HasProperty("_Color");
                Log(Level.Debug, "Money with cents: wallet text shader " + (tintedMaterial == null || tintedMaterial.shader == null ? "-" : tintedMaterial.shader.name) + (colour ? ", tinted by _Color" : ", no _Color (no red)"));
                if (!colour) { tintedMaterial = null; return; }
                gameColour = tintedMaterial.color;
            }
            if (tintedMaterial != null) { tintedMaterial.color = debt ? DebtColour : gameColour; }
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
            pending = false;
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
