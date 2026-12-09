using System.Linq;

namespace NorasJalopyMods.Core.Tests
{
    public class HelperEconomyStepRulesTests
    {
        [Theory]
        [InlineData(0, 1, 3)]
        [InlineData(0, 4, 1)]
        [InlineData(0, 5, 5)]
        [InlineData(1, 5, 1)]
        [InlineData(2, 1, 5)]
        [InlineData(3, 1, 1)]
        [InlineData(4, 4, 5)]
        [InlineData(5, 2, 1)]
        public void Step_follows_the_table(int country, int state, int step)
        {
            Assert.Equal(step, HelperEconomyStepRules.Step(country, state));
        }

        [Theory]
        [InlineData(50, "00,50")]
        [InlineData(100, "01,00")]
        [InlineData(125, "01,25")]
        [InlineData(200, "02,00")]
        [InlineData(1050, "10,50")]
        [InlineData(-5, "00,00")]
        public void The_price_board_reads_like_the_games_board(int cents, string text)
        {
            Assert.Equal(text, HelperEconomyStepRules.SignText(cents));
        }

        [Fact]
        public void Every_country_has_each_step_once()
        {
            for (int c = 0; c < HelperEconomyStepRules.Countries; c++)
            {
                var steps = Enumerable.Range(1, 5).Select(s => HelperEconomyStepRules.Step(c, s)).OrderBy(s => s);
                Assert.Equal(new[] { 1, 2, 3, 4, 5 }, steps);
            }
        }

        // Within each country the step follows the alcohol tier of the state (docs/economy-states.md):
        // the higher the tier (the cheaper alcohol), the lower the step.
        [Fact]
        public void Step_falls_as_the_alcohol_tier_rises()
        {
            int[,] alcohol =
            {
                { 2, 3, 1, 5, 0 },
                { 1, 2, 0, 4, 5 },
                { 0, 1, 5, 3, 4 },
                { 5, 0, 4, 2, 3 },
                { 4, 5, 3, 1, 2 },
                { 3, 4, 2, 0, 1 },
            };
            for (int c = 0; c < 6; c++)
            {
                for (int a = 1; a <= 5; a++)
                {
                    for (int b = 1; b <= 5; b++)
                    {
                        if (alcohol[c, a - 1] > alcohol[c, b - 1]) { Assert.True(HelperEconomyStepRules.Step(c, a) < HelperEconomyStepRules.Step(c, b)); }
                    }
                }
            }
        }

        [Theory]
        [InlineData(-1, 3)]
        [InlineData(6, 3)]
        [InlineData(0, 0)]
        [InlineData(0, 6)]
        public void Step_outside_the_game_is_unknown(int country, int state)
        {
            Assert.Equal(0, HelperEconomyStepRules.Step(country, state));
        }

        [Theory]
        [InlineData(1, 50)]
        [InlineData(2, 100)]
        [InlineData(3, 125)]
        [InlineData(4, 150)]
        [InlineData(5, 200)]
        [InlineData(0, 100)]
        public void Fuel_price_per_step(int step, int cents)
        {
            Assert.Equal(cents, HelperEconomyStepRules.FuelPriceCents(step));
        }

        [Theory]
        [InlineData(1, "0.8")]
        [InlineData(2, "1.0")]
        [InlineData(3, "1.25")]
        [InlineData(4, "1.5")]
        [InlineData(5, "1.75")]
        [InlineData(0, "1")]
        public void Part_factor_per_step(int step, string factor)
        {
            Assert.Equal(decimal.Parse(factor, System.Globalization.CultureInfo.InvariantCulture), HelperEconomyStepRules.PartFactor(step));
        }

        [Theory]
        [InlineData(35f, "0.8", 28f)]
        [InlineData(35f, "1.25", 44f)]
        [InlineData(30f, "1.75", 53f)]
        [InlineData(25f, "1.5", 38f)]
        [InlineData(25f, "0.8", 20f)]
        [InlineData(1f, "0.8", 1f)]
        [InlineData(12.5f, "1", 12.5f)]
        [InlineData(0f, "1.75", 0f)]
        public void Part_price_is_rounded_to_whole_numbers(float original, string factor, float price)
        {
            Assert.Equal(price, HelperEconomyStepRules.PartPrice(original, decimal.Parse(factor, System.Globalization.CultureInfo.InvariantCulture)));
        }

        [Theory]
        // The game's rule at 1.00: the counter stops at the whole money.
        [InlineData(20, 0, 100, 20)]
        [InlineData(20, 99, 100, 20)]
        [InlineData(20, 0, 200, 10)]
        [InlineData(20, 50, 125, 16)]
        [InlineData(5, 0, 50, 10)]
        // Not even one litre: stop at once.
        [InlineData(0, 0, 100, 1)]
        [InlineData(1, 0, 200, 1)]
        [InlineData(-3, 0, 100, 1)]
        public void Litre_limit(int whole, int cents, int price, int limit)
        {
            Assert.Equal(limit, HelperEconomyStepRules.LitreLimit(whole, cents, price));
        }

        [Theory]
        [InlineData(0, new[] { 0, 0, 0, 0 })]
        [InlineData(125, new[] { 0, 1, 2, 5 })]
        [InlineData(3750, new[] { 3, 7, 5, 0 })]
        [InlineData(9999, new[] { 9, 9, 9, 9 })]
        [InlineData(10050, new[] { 0, 0, 5, 0 })]
        public void Digits_of_the_price_wheels(int cents, int[] digits)
        {
            Assert.Equal(digits, HelperEconomyStepRules.Digits(cents));
        }

        [Theory]
        [InlineData(0, 5, 5)]
        [InlineData(7, 2, 5)]
        [InlineData(3, 3, 0)]
        [InlineData(9, 0, 1)]
        public void Wheels_turn_forward(int from, int to, int steps)
        {
            Assert.Equal(steps, HelperEconomyStepRules.Turn(from, to));
        }

        [Fact]
        public void Pump_amount_follows_the_litres()
        {
            Assert.Equal(0, HelperEconomyStepRules.PumpCents(0, 125));
            Assert.Equal(1625, HelperEconomyStepRules.PumpCents(13, 125));
        }

        [Theory]
        [InlineData(0f, "00.00")]
        [InlineData(1.25f, "01.25")]
        [InlineData(12.5f, "12.50")]
        [InlineData(37.75f, "37.75")]
        public void Till_text_has_two_decimals(float price, string text)
        {
            Assert.Equal(text, HelperEconomyStepRules.TillText(price));
        }

        [Fact]
        public void Till_text_ignores_the_culture()
        {
            var old = System.Globalization.CultureInfo.CurrentCulture;
            try
            {
                System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("de-DE");
                Assert.Equal("01.25", HelperEconomyStepRules.TillText(1.25f));
                Assert.Equal("1.25", HelperEconomyStepRules.Money(125));
            }
            finally { System.Globalization.CultureInfo.CurrentCulture = old; }
        }
    }
}
