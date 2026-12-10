using System;
using System.Globalization;

namespace NorasJalopyMods
{
    // Pure rules of Money with cents (docs/game/economy.md), engine-free so the app-side tests can
    // check them. The wallet keeps the whole part (Wallet.totalWealth); the mod keeps the cents
    // (0..99) beside it.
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

        // The amount as the wallet note shows it: "123.45", whatever the culture.
        public static string Text(int whole, int cents)
        {
            return whole.ToString(CultureInfo.InvariantCulture) + "." + cents.ToString("00", CultureInfo.InvariantCulture);
        }

        // The save value: the whole amount in cents. A value that does not fit an int is stored as 0,
        // which Decode reads as "no cents" for any other whole part.
        public static int Encode(int whole, int cents)
        {
            long v = whole * 100L + cents;
            return v < 0 || v > int.MaxValue ? 0 : (int)v;
        }

        // The cents of a stored value, or 0 when its whole part is not the loaded wallet's (the
        // value is left from a save made while the mod was off).
        public static int Decode(int stored, int whole)
        {
            return stored >= 0 && stored / 100 == whole ? stored % 100 : 0;
        }
    }
}
