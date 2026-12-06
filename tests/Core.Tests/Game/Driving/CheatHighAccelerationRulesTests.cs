using System.Linq;

namespace NorasJalopyMods.Core.Tests
{
    public class CheatHighAccelerationRulesTests
    {
        [Theory]
        [InlineData("1.5", 1.5f)]
        [InlineData("2", 2f)]
        [InlineData("3", 3f)]
        [InlineData(" 4.5 ", 4.5f)]
        [InlineData("5", 5f)]
        [InlineData("game", 1f)]
        [InlineData("1", 1f)]
        [InlineData("5.5", 1f)]
        [InlineData("2,5", 1f)]
        [InlineData("", 1f)]
        [InlineData(null, 1f)]
        public void A_value_gives_its_factor_or_the_games_torque(string value, float expected)
        {
            Assert.Equal(expected, CheatHighAccelerationRules.Factor(value));
        }

        [Fact]
        public void The_factors_run_from_one_and_a_half_to_five_in_halves()
        {
            Assert.Equal(Enumerable.Range(3, 8).Select(i => i * 0.5f), CheatHighAccelerationRules.Factors.Select(CheatHighAccelerationRules.Factor));
        }

        [Fact]
        public void The_catalog_offers_the_game_and_every_factor_starting_at_three()
        {
            ModInfo mod = ModCatalog.Current.Find(ModKeys.HighAcceleration);
            Assert.True(mod.SwitchWithList);
            Assert.Equal(new[] { "game" }.Concat(CheatHighAccelerationRules.Factors), mod.Options.Select(o => o.Value));
            Assert.Equal("3", mod.Options[mod.DefaultIndex].Value);
        }
    }
}
