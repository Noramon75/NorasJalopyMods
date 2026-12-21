namespace NorasJalopyMods.Core.Tests
{
    public class QolStableMotelPricesRulesTests
    {
        const int Base = 20;

        // Way out: the leg into a town starts one country behind it.
        [Theory]
        [InlineData(0, 1, 20)] // Dresden
        [InlineData(1, 2, 20)] // Sturovo
        [InlineData(2, 3, 25)] // Letenye
        [InlineData(3, 4, 30)] // Dubrovnik
        [InlineData(4, 5, 35)] // Malko Tarnovo
        [InlineData(5, 6, 40)] // Istanbul
        public void On_the_way_out_the_price_is_the_games(int routeLevel, int country, int expected)
        {
            Assert.Equal(0, QolStableMotelPricesRules.Correction(routeLevel, country));
            Assert.Equal(expected, Base + QolStableMotelPricesRules.Correction(routeLevel, country) + QolStableMotelPricesRules.GameSurcharge(routeLevel));
        }

        // Way home: the leg starts one country ahead, Istanbul's level 6 first.
        [Theory]
        [InlineData(6, 5, 35)] // Malko Tarnovo, the game's 45
        [InlineData(5, 4, 30)] // Dubrovnik, 40
        [InlineData(4, 3, 25)] // Letenye, 35
        [InlineData(3, 2, 20)] // Sturovo, 30
        [InlineData(2, 1, 20)] // Dresden, 25
        public void On_the_way_home_the_price_is_the_towns_price_of_the_way_out(int routeLevel, int country, int expected)
        {
            Assert.Equal(expected, Base + QolStableMotelPricesRules.Correction(routeLevel, country) + QolStableMotelPricesRules.GameSurcharge(routeLevel));
        }

        [Theory]
        [InlineData(-1, 0)]
        [InlineData(0, 0)]
        [InlineData(1, 0)]
        [InlineData(2, 5)]
        [InlineData(6, 25)]
        [InlineData(7, 0)]
        public void The_games_surcharge_follows_SetMotelPrice(int routeLevel, int expected)
        {
            Assert.Equal(expected, QolStableMotelPricesRules.GameSurcharge(routeLevel));
        }

        [Theory]
        [InlineData(0, 0)]
        [InlineData(1, 0)]
        [InlineData(2, 0)]
        [InlineData(3, 5)]
        [InlineData(6, 20)]
        [InlineData(7, 0)]
        public void An_unknown_country_adds_nothing(int country, int expected)
        {
            Assert.Equal(expected, QolStableMotelPricesRules.TownSurcharge(country));
        }

        [Fact]
        public void Hard_mode_requires_the_mod_in_both_levels()
        {
            Assert.Contains(ModKeys.StableMotelPrices, BigHardModeRules.Required(BigHardModeRules.Hard));
            Assert.Contains(ModKeys.StableMotelPrices, BigHardModeRules.Required(BigHardModeRules.HardPlus));
        }
    }
}
