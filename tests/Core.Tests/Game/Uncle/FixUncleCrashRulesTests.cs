namespace NorasJalopyMods.Core.Tests
{
    public class FixUncleCrashRulesTests
    {
        const float Never = -1000f;

        [Fact]
        public void A_quiet_uncle_reacts_to_the_first_collision()
        {
            Assert.True(FixUncleCrashRules.Reacts(false, false, 5f, Never));
        }

        [Fact]
        public void A_talking_uncle_does_not_react()
        {
            Assert.False(FixUncleCrashRules.Reacts(true, false, 5f, Never));
        }

        [Fact]
        public void A_pending_collision_line_blocks_a_second_reaction()
        {
            Assert.False(FixUncleCrashRules.Reacts(false, true, 5f, Never));
        }

        [Theory]
        [InlineData(0f, false)]
        [InlineData(0.5f, false)]
        [InlineData(0.99f, false)]
        [InlineData(1f, true)]
        [InlineData(3f, true)]
        public void Reactions_keep_the_cooldown(float since, bool reacts)
        {
            Assert.Equal(reacts, FixUncleCrashRules.Reacts(false, false, 10f + since, 10f));
        }

        [Theory]
        [InlineData(0.5f, 30, false)]  // the game's own start of the line, normal frame rate
        [InlineData(1.9f, 200, false)]
        [InlineData(2.5f, 6, false)]   // 2 to 3 frames per second: the line may still start
        [InlineData(2f, 10, true)]
        [InlineData(4f, 12, true)]     // 3 frames per second
        public void A_line_without_a_bubble_is_stuck_after_time_and_frames(float seconds, int frames, bool stuck)
        {
            Assert.Equal(stuck, FixUncleCrashRules.Stuck(seconds, frames));
        }
    }
}
