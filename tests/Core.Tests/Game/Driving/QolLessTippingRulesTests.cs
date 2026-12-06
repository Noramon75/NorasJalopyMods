namespace NorasJalopyMods.Core.Tests
{
    public class QolLessTippingRulesTests
    {
        static float Default(float roll, float rate) =>
            QolLessTippingRules.Correction(roll, rate, QolLessTippingRules.Limit, QolLessTippingRules.Stiffness, QolLessTippingRules.Damping, QolLessTippingRules.MaxAcceleration);

        [Theory]
        [InlineData(0f, 0f)]
        [InlineData(4.9f, 3f)]      // within the limit: free, even rolling fast
        [InlineData(-5f, -2f)]
        public void Within_the_limit_nothing_acts(float roll, float rate)
        {
            Assert.Equal(0f, Default(roll, rate));
        }

        [Fact]
        public void Beyond_the_limit_it_acts_against_the_roll_and_grows_with_the_excess()
        {
            float right10 = Default(10f, 0f), right15 = Default(15f, 0f), left10 = Default(-10f, 0f);
            Assert.True(right10 < 0f);
            Assert.True(right15 < right10);
            Assert.Equal(-right10, left10, 4);
            // 5 degrees beyond the limit: stiffness times the excess in radians.
            Assert.Equal(-QolLessTippingRules.Stiffness * 5f * (float)System.Math.PI / 180f, right10, 3);
        }

        [Fact]
        public void Rolling_further_out_is_damped_rolling_back_is_not()
        {
            float still = Default(10f, 0f);
            Assert.True(Default(10f, 1f) < still);
            Assert.Equal(still, Default(10f, -1f));
            Assert.True(Default(-10f, -1f) > Default(-10f, 0f));
        }

        [Fact]
        public void The_hold_back_is_capped()
        {
            Assert.Equal(-QolLessTippingRules.MaxAcceleration, Default(80f, 5f));
            Assert.Equal(QolLessTippingRules.MaxAcceleration, Default(-80f, -5f));
        }

        [Fact]
        public void The_mod_is_quality_of_life_and_acts_at_once()
        {
            ModInfo mod = ModCatalog.Current.Find(ModKeys.LessTipping);
            Assert.Equal(ModTab.QualityOfLife, mod.Tab);
            Assert.Equal("Driving", mod.Category);
            Assert.Equal(ModApplies.Now, mod.Applies);
            Assert.False(mod.HasOptions);
        }
    }
}
