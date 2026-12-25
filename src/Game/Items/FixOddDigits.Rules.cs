using System;
using System.Globalization;

namespace NorasJalopyMods
{
    // Fix: Odd digits on notepad and till, the texts (game side: Items/FixOddDigits.cs).
    public static class FixOddDigitsRules
    {
        // A part value on the notepad: at most four decimals, which every real value of a part keeps
        // (0.065 l at 90 % is 0.0585), without the binary remainder of a difference (0.001999999).
        public static string Number(float value)
        {
            // + 0.0 turns a rounded negative zero into zero.
            return (Math.Round((double)value, 4) + 0.0).ToString("0.####");
        }

        // A price the game has written as value.ToString() + "0" or + ".00", with a "0" in front
        // below 10: with two decimals. The "0" is meant for values with one decimal; one with two
        // gets a third ("1.250"), and ".00" behind a broken value gives "6.3.00".
        public static string Price(string gameText)
        {
            if (string.IsNullOrEmpty(gameText)) { return gameText; }
            string body = gameText.EndsWith(".00", StringComparison.Ordinal) ? gameText.Substring(0, gameText.Length - 3)
                : gameText.EndsWith("0", StringComparison.Ordinal) ? gameText.Substring(0, gameText.Length - 1) : null;
            float value;
            if (body == null || !float.TryParse(body, NumberStyles.Float, CultureInfo.CurrentCulture, out value)) { return gameText; }
            return HelperEconomyStepRules.TillText((float)(Math.Round((double)value, 2) + 0.0));
        }
    }
}
