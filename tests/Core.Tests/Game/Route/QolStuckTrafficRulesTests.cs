namespace NorasJalopyMods.Core.Tests
{
    // The rule of AI cars removed when stuck.
    public class QolStuckTrafficRulesTests
    {
        [Theory]
        [InlineData(0f, 0f, 1f)]      // standing
        [InlineData(10f, 2.9f, 11f)]  // rocking or pushing against a wall
        [InlineData(29f, 3f, 0f)]     // drives again: starts from 0
        [InlineData(30f, 80f, 0f)]
        public void Slow_seconds_add_up_and_driving_starts_again(float stuck, float speed, float next)
        {
            Assert.Equal(next, QolStuckTrafficRules.Next(stuck, speed, 1f));
        }

        [Fact]
        public void A_car_goes_after_30_slow_seconds()
        {
            float stuck = 0f;
            for (int i = 0; i < 29; i++) { stuck = QolStuckTrafficRules.Next(stuck, 0.5f, 1f); }
            Assert.False(QolStuckTrafficRules.Removes(stuck));
            stuck = QolStuckTrafficRules.Next(stuck, 0.5f, 1f);
            Assert.True(QolStuckTrafficRules.Removes(stuck));
        }
    }
}
