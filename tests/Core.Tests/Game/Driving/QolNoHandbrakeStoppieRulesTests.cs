namespace NorasJalopyMods.Core.Tests
{
    public class QolNoHandbrakeStoppieRulesTests
    {
        const float Step = 0.02f;
        const float Rad = (float)(System.Math.PI / 180.0);

        static float Held(float pitch, float rate) =>
            QolNoHandbrakeStoppieRules.HeldRate(pitch, rate, QolNoHandbrakeStoppieRules.Limit, QolNoHandbrakeStoppieRules.Return, Step);

        static bool Starts(bool was, bool now, float speed) =>
            QolNoHandbrakeStoppieRules.StartsHold(was, now, speed, QolNoHandbrakeStoppieRules.MinSpeed);

        [Fact]
        public void The_hold_starts_only_when_driving_mode_ends_at_speed()
        {
            Assert.True(Starts(true, false, 60f));
            Assert.True(Starts(true, false, QolNoHandbrakeStoppieRules.MinSpeed));
            Assert.False(Starts(true, false, 5f));      // parking at walking pace
            Assert.False(Starts(false, false, 60f));    // not driving before: pushed or rolling
            Assert.False(Starts(true, true, 60f));      // still driving
            Assert.False(Starts(false, true, 60f));     // driving off
        }

        [Theory]
        [InlineData(0f, -1f)]     // nose going up: kept
        [InlineData(-3f, -0.5f)]
        [InlineData(0f, 0.1f)]    // nose going down slowly, far from the limit: kept
        public void Within_the_limit_a_slow_movement_is_kept(float pitch, float rate)
        {
            Assert.Equal(rate, Held(pitch, rate));
        }

        [Fact]
        public void Within_the_limit_the_nose_may_go_down_only_as_far_as_the_limit_in_one_step()
        {
            float pitch = 0f;
            float held = Held(pitch, 2f);
            Assert.Equal((QolNoHandbrakeStoppieRules.Limit - pitch) * Rad / Step, held, 4);
            Assert.True(held < 2f);
        }

        [Fact]
        public void Beyond_the_limit_the_nose_comes_back_up()
        {
            float at5 = Held(5f, 0f), at10 = Held(10f, 0f);
            Assert.True(at5 < 0f);
            Assert.True(at10 < at5);
            Assert.Equal(-QolNoHandbrakeStoppieRules.Return * (5f - QolNoHandbrakeStoppieRules.Limit) * Rad, at5, 4);
            // Coming back up faster than that is kept.
            Assert.Equal(-1f, Held(5f, -1f));
            // Going further down is stopped.
            Assert.Equal(at5, Held(5f, 2f));
        }

        [Fact]
        public void The_mod_is_quality_of_life_and_acts_at_once()
        {
            ModInfo mod = ModCatalog.Current.Find(ModKeys.NoHandbrakeStoppie);
            Assert.Equal(ModTab.QualityOfLife, mod.Tab);
            Assert.Equal("Driving", mod.Category);
            Assert.Equal(ModApplies.Now, mod.Applies);
            Assert.False(mod.HasOptions);
        }
    }
}
