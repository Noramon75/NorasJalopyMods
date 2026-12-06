namespace NorasJalopyMods.Core.Tests
{
    public class QolRealisticOilRulesTests
    {
        // The value the game computes for a base of 100 with its factor, rescaled to the mod's factor.
        static float Game(float baseValue, float factor) => baseValue * (1f + factor);

        [Theory]
        [InlineData(0, 100f)]   // no oil: the game's +20 % goes, range as without the mix
        [InlineData(1, 120f)]   // lean: +20 %
        [InlineData(2, 110f)]   // optimal: +10 %
        [InlineData(3, 90f)]    // rich: -10 %
        public void Range_follows_the_mods_factors(int mix, float expected)
        {
            float game = Game(100f, QolRealisticOilRules.GameRange[mix]);
            Assert.Equal(expected, QolRealisticOilRules.Rescale(game, mix, QolRealisticOilRules.GameRange, QolRealisticOilRules.Range), 3);
        }

        [Theory]
        [InlineData(0, 85f)]
        [InlineData(1, 100f)]
        [InlineData(2, 102.5f)]
        [InlineData(3, 105f)]
        public void Top_speed_follows_the_mods_factors(int mix, float expected)
        {
            float game = Game(100f, QolRealisticOilRules.GameTopSpeed[mix]);
            Assert.Equal(expected, QolRealisticOilRules.Rescale(game, mix, QolRealisticOilRules.GameTopSpeed, QolRealisticOilRules.TopSpeed), 3);
        }

        [Theory]
        [InlineData(0, 110f)]   // no oil: sluggish (a higher value is slower)
        [InlineData(1, 100f)]
        [InlineData(2, 90f)]
        [InlineData(3, 80f)]    // rich: quickest
        public void Acceleration_follows_the_top_speed(int mix, float expected)
        {
            float game = Game(100f, QolRealisticOilRules.GameAcceleration[mix]);
            Assert.Equal(expected, QolRealisticOilRules.Rescale(game, mix, QolRealisticOilRules.GameAcceleration, QolRealisticOilRules.Acceleration), 3);
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(4)]
        public void An_unknown_mix_keeps_the_value(int mix)
        {
            Assert.Equal(42f, QolRealisticOilRules.Rescale(42f, mix, QolRealisticOilRules.GameRange, QolRealisticOilRules.Range));
        }
    }
}
