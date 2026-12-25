using System;

namespace NorasJalopyMods.Core.Tests
{
    public class FixFordFenceRulesTests
    {
        [Fact]
        public void The_line_is_complete() => Assert.Equal(47, FixFordFenceRules.Stretches);

        [Fact]
        public void Every_stretch_lies_along_the_line_and_is_thicker_to_the_far_side()
        {
            float[] line = FixFordFenceRules.Line;
            for (int i = 0; i < FixFordFenceRules.Stretches; i++)
            {
                FixFordFenceRules.Stretch(i, out float x, out float z, out float angle, out float length);
                double dx = Math.Sin(angle * Math.PI / 180), dz = Math.Cos(angle * Math.PI / 180);
                float ax = line[2 * i], az = line[2 * i + 1], bx = line[2 * i + 2], bz = line[2 * i + 3];
                Assert.Equal(bx - ax, dx * (length - 0.6), 2);
                Assert.Equal(bz - az, dz * (length - 0.6), 2);
                // Distance of the box's middle to the right of the line; the track is on the right.
                double right = (x - ax) * dz - (z - az) * dx;
                Assert.Equal(-0.33, right, 2);
                Assert.Equal(0.32, right + FixFordFenceRules.Half, 2);
            }
        }

        [Fact]
        public void The_wreck_beside_the_track_is_on_the_right()
        {
            // The wreck place (113.2, -202.6) and the stretch next to it.
            FixFordFenceRules.Stretch(45, out float x, out float z, out float angle, out _);
            double dx = Math.Sin(angle * Math.PI / 180), dz = Math.Cos(angle * Math.PI / 180);
            Assert.True((113.2 - x) * dz - (-202.6 - z) * dx > FixFordFenceRules.Half);
        }
    }
}
