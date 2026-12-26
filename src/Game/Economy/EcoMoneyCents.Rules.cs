using System;
using System.Globalization;

namespace NorasJalopyMods
{
    // Pure rules of Money with cents (docs/game/economy.md), engine-free so the app-side tests can
    // check them. The wallet keeps the whole part (Wallet.totalWealth); the mod keeps the cents
    // (0..99) beside it. The amount is whole + cents / 100 for either sign: a debt of 6.50 is the
    // whole part -7 with 50 cents, which is what Pay gives when a price takes the wallet below 0.
    internal static class EcoMoneyCentsRules
    {
        // The save key of the cents: the whole amount in cents (whole * 100 + cents), so that a value
        // left from a save made while the mod was off is recognised by its whole part and ignored.
        public const string SaveKey = "norasMoneyInCents";
        // The game's save key of the whole part (Wallet.totalWealth).
        public const string WholeKey = "moneyAmount";

        // Added to the funds in the affordability check: the game sums prices as floats, so a total
        // that is exactly what the player holds can come out a few millionths too high. Well below
        // half a cent, which is what a payment is rounded to.
        public const float Tolerance = 0.004f;

        // The price in cents, rounded to the nearest cent (negative for a net payout).
        public static int PriceCents(float price)
        {
            return (int)Math.Round((double)price * 100.0, MidpointRounding.AwayFromZero);
        }

        // Pays a price (negative: receives): the whole units to add to the wallet's incomingFunds
        // (negative for a payment) and the cents that stay. The price is rounded to cents, the
        // cents are carried across the unit boundary in both directions.
        public static void Pay(int cents, float price, out int whole, out int newCents)
        {
            long t = cents - (long)PriceCents(price);
            long w = t >= 0 ? t / 100 : -((-t + 99) / 100);
            whole = (int)w;
            newCents = (int)(t - w * 100);
        }

        // What the player can spend, compared with a float price.
        public static float Funds(int whole, int cents)
        {
            return whole + cents / 100f + Tolerance;
        }

        // The amount as the wallet note shows it: "123.45", whatever the culture. A debt has no minus
        // sign (the note's texture already carries a small struck-through "1" in front, which with a
        // "-" looks like "±"): "6.50" for the whole part -7 with 50 cents; the note's red marks it.
        public static string Text(int whole, int cents)
        {
            long total = whole * 100L + cents;
            long size = Math.Abs(total);
            return (size / 100).ToString(CultureInfo.InvariantCulture) + "." + (size % 100).ToString("00", CultureInfo.InvariantCulture);
        }

        // The save value: the whole amount in cents, also below 0. A value that does not fit an int
        // is stored as 0, which Decode reads as "no cents" for any other whole part.
        public static int Encode(int whole, int cents)
        {
            long v = whole * 100L + cents;
            return v < int.MinValue || v > int.MaxValue ? 0 : (int)v;
        }

        // The cents of a stored value, or 0 when its whole part (rounded down, so -650 is -7 with 50
        // cents) is not the loaded wallet's: the value is left from a save made while the mod was
        // off, or from a save that stored 0 for a debt.
        public static int Decode(int stored, int whole)
        {
            long w = stored >= 0 ? stored / 100 : -((-(long)stored + 99) / 100);
            return w == whole ? (int)(stored - w * 100) : 0;
        }
    }
}
