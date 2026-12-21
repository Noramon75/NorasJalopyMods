namespace NorasJalopyMods.Core.Tests
{
    // Barrier closes behind the car: the gate plane and the car's box (BigBorderCloseBehindRules).
    public class BigBorderCloseBehindRulesTests
    {
        [Fact]
        public void Direction_points_from_the_car_to_the_gate()
        {
            Assert.True(BigBorderCloseBehindRules.Direction(0f, 0f, 0f, 10f, out float nx, out float nz));
            Assert.Equal(0f, nx, 4);
            Assert.Equal(1f, nz, 4);
            Assert.True(BigBorderCloseBehindRules.Direction(10f, 5f, 7f, 1f, out nx, out nz));
            Assert.Equal(-0.6f, nx, 4);
            Assert.Equal(-0.8f, nz, 4);
        }

        [Fact]
        public void No_direction_when_the_car_stands_at_the_gate()
        {
            Assert.False(BigBorderCloseBehindRules.Direction(3f, 3f, 3f, 3f, out _, out _));
        }

        [Theory]
        // Gate at z = 10, driving towards +z, a car 4 long and 2 wide.
        [InlineData(6f, 10f, false)]   // at the window, before the gate
        [InlineData(9f, 13f, false)]   // in the gate
        [InlineData(11f, 15f, false)]  // past it, but within the margin of 2.5
        [InlineData(12.6f, 16.6f, true)]
        public void Passed_only_when_every_corner_is_beyond_the_margin(float minZ, float maxZ, bool passed)
        {
            Assert.Equal(passed, BigBorderCloseBehindRules.Passed(-1f, 1f, minZ, maxZ, 0f, 10f, 0f, 1f, 2.5f));
        }

        [Fact]
        public void A_diagonal_direction_takes_the_nearest_corner()
        {
            float n = (float)System.Math.Sqrt(0.5);
            // Box from (10, 10) to (12, 12), plane through the origin facing (1, 1): nearest corner (10, 10).
            Assert.Equal(20f * n, BigBorderCloseBehindRules.NearestBeyond(10f, 12f, 10f, 12f, 0f, 0f, n, n), 3);
            // Facing (-1, -1): nearest corner (12, 12), far behind the plane.
            Assert.Equal(-24f * n, BigBorderCloseBehindRules.NearestBeyond(10f, 12f, 10f, 12f, 0f, 0f, -n, -n), 3);
        }
    }
}
