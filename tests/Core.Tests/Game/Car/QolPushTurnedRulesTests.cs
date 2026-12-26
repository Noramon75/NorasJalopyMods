namespace NorasJalopyMods.Core.Tests
{
    public class QolPushTurnedRulesTests
    {
        // The game's values while the car is pushed: maxTorque 0.5, multiplier 5, change-over 7.5.
        static float Backward(float torque, float speed) => QolPushTurnedRules.Backward(torque, 0.5f, 5f, speed, 7.5f);

        [Theory]
        [InlineData(0f)]
        [InlineData(-3f)]
        [InlineData(4f)]
        public void The_reverse_key_pushes_as_strongly_as_the_forward_key(float speed)
        {
            Assert.Equal(-3.75f, Backward(-1f, speed), 4);
        }

        [Theory]
        [InlineData(-0.2f, -0.75f)]
        [InlineData(-1.5f, -3.75f)]
        public void A_reverse_axis_is_raised_by_the_same_ratio_up_to_the_forward_key(float torque, float expected)
        {
            Assert.Equal(expected, Backward(torque, 0f), 4);
        }

        [Theory]
        [InlineData(0f)]
        [InlineData(0.5f)]
        [InlineData(3.75f)]
        public void A_forward_torque_stays(float torque)
        {
            Assert.Equal(torque, Backward(torque, 0f));
        }

        [Theory]
        [InlineData(-7.5f)]
        [InlineData(-12f)]
        public void At_the_change_over_speed_the_help_ends(float speed)
        {
            Assert.Equal(-1f, Backward(-1f, speed));
        }

        [Fact]
        public void A_torque_raised_before_is_not_raised_again()
        {
            Assert.Equal(-3.75f, Backward(-3.75f, 0f));
        }
    }
}
