using System;
using System.Globalization;

namespace NorasJalopyMods
{
    // Pure rules of the price step that Fuel price by economy and Part prices by economy share
    // (docs/game/economy.md#price-step-per-country-and-economy-state), engine-free so the app-side
    // tests can check them.
    //
    // Every country has its own order of the trip's five economy states: the state in which
    // alcohol is plentiful there (tier 5) is step 1, the cheapest, the state in which the country
    // only buys alcohol (tier 0) is step 5, the dearest, and the states between follow the
    // alcohol tier (docs/economy-states.md). Bulgaria has no tier 0 and Turkey no tier 5 for
    // alcohol in the states 1 to 5, so their order fills those ends. Each country has each step
    // exactly once.
    internal static class HelperEconomyStepRules
    {
        // The game's countries in the order of Store.countryCode: Germany, Czechoslovakia,
        // Hungary, Yugoslavia, Bulgaria, Turkey.
        public const int Countries = 6;
        public const int Germany = 0;

        // Step per country (row, Store.countryCode) and economy state (column, state 1 to 5).
        static readonly int[,] Steps =
        {
            { 3, 2, 4, 1, 5 },
            { 4, 3, 5, 2, 1 },
            { 5, 4, 1, 3, 2 },
            { 1, 5, 2, 4, 3 },
            { 2, 1, 3, 5, 4 },
            { 2, 1, 3, 5, 4 },
        };

        // Fuel per litre in cents, per step 1 to 5; the game charges 1.00 everywhere.
        static readonly int[] FuelCents = { 50, 100, 125, 150, 200 };

        // Factor on the catalogue price of parts and extras, per step 1 to 5.
        static readonly decimal[] PartFactors = { 0.8m, 1.0m, 1.25m, 1.5m, 1.75m };

        public const int GameFuelCents = 100;

        // The step (1 to 5) of a country (0 to 5) in an economy state (1 to 5); 0 when either is
        // outside the game's range, which the prices below read as the game's own price.
        public static int Step(int country, int state)
        {
            if (country < 0 || country >= Countries || state < 1 || state > 5) { return 0; }
            return Steps[country, state - 1];
        }

        public static int FuelPriceCents(int step)
        {
            return step >= 1 && step <= FuelCents.Length ? FuelCents[step - 1] : GameFuelCents;
        }

        public static decimal PartFactor(int step)
        {
            return step >= 1 && step <= PartFactors.Length ? PartFactors[step - 1] : 1m;
        }

        // The catalogue price for a factor: the original price at factor 1 (unchanged, so the
        // game's own values stay exact), otherwise the product rounded to a whole number (half
        // away from zero) and at least 1 for an item that costs anything. Decimal keeps 0.8 and
        // the halves exact.
        public static float PartPrice(float original, decimal factor)
        {
            if (factor == 1m || original <= 0f) { return original; }
            decimal price = Math.Round((decimal)original * factor, MidpointRounding.AwayFromZero);
            return (float)Math.Max(1m, price);
        }

        // The litres the pump lets the player buy before it stops: the game compares its litre
        // counter (RefuelLogic.fuelWatcher, 1 + the litres billed) with the whole money, so it
        // stops with one litre's price to spare; the same rule with the price per litre and the
        // money in cents. At least 1, so the pump stops at once when not even that is left (the
        // game, at 0 money, keeps filling and takes the fuel back at the till).
        public static int LitreLimit(int wholeMoney, int cents, int priceCents)
        {
            if (priceCents <= 0) { return Math.Max(1, wholeMoney); }
            long money = (long)wholeMoney * 100 + cents;
            long litres = money <= 0 ? 0 : money / priceCents;
            return (int)Math.Max(1, Math.Min(int.MaxValue, litres));
        }

        // The pump amount for the litres billed, in cents.
        public static int PumpCents(int litres, int priceCents)
        {
            return litres <= 0 ? 0 : litres * priceCents;
        }

        // The digits of the pump's price wheels for an amount in cents: tens, units, tenths,
        // hundredths (RefuelLogic.priceObjs 0 to 3, PriceDial_1000 to PriceDial_0001). The wheels
        // count to 99.99 and then start at 0 again.
        public static int[] Digits(int cents)
        {
            int c = cents < 0 ? 0 : cents % 10000;
            return new[] { c / 1000, c / 100 % 10, c / 10 % 10, c % 10 };
        }

        // Forward steps of a wheel from one digit to another (a wheel only turns forward).
        public static int Turn(int from, int to)
        {
            return ((to - from) % 10 + 10) % 10;
        }

        // The till's text for a price, as its reset text "00.00" is written: two decimals, a
        // leading zero below 10, a point whatever the culture.
        public static string TillText(float price)
        {
            string text = price.ToString("0.00", CultureInfo.InvariantCulture);
            return price >= 0f && price < 10f ? "0" + text : text;
        }

        // The price board's text for a price per litre in cents, as the game's board reads
        // "01,00": two digits, a comma, two decimals ("00,50", "01,25", "02,00").
        public static string SignText(int cents)
        {
            int c = cents < 0 ? 0 : cents % 10000;
            return (c / 100).ToString("00", CultureInfo.InvariantCulture) + "," + (c % 100).ToString("00", CultureInfo.InvariantCulture);
        }

        // A price per litre in cents as text, e.g. "1.25".
        public static string Money(int cents)
        {
            return (cents / 100).ToString(CultureInfo.InvariantCulture) + "." + (cents % 100).ToString("00", CultureInfo.InvariantCulture);
        }
    }
}
