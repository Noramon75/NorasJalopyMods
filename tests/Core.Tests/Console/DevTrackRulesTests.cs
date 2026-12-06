using System;
using System.Collections.Generic;
using System.Linq;

namespace NorasJalopyMods.Core.Tests
{
    public class DevTrackRulesTests
    {
        static double Gap(DevTrackRules.Point a, DevTrackRules.Point b)
        {
            double dx = b.X - a.X, dy = b.Y - a.Y, dz = b.Z - a.Z;
            return Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        // Every step to the next point, the last one back to the start.
        static IEnumerable<double> Steps(List<DevTrackRules.Point> p)
        {
            for (int i = 0; i < p.Count; i++) { yield return Gap(p[i], p[(i + 1) % p.Count]); }
        }

        [Theory]
        [InlineData(200f, 0f, 50f)]
        [InlineData(200f, 10f, 50f)]
        [InlineData(1000f, -30f, 15f)]
        [InlineData(0f, 0f, 30f)]
        [InlineData(10000f, 30f, 1000f)]
        [InlineData(30f, 20f, 100f)]
        public void The_oval_is_closed_without_gaps(float length, float angle, float radius)
        {
            List<DevTrackRules.Point> p = DevTrackRules.Path(length, angle, radius);
            Assert.True(p.Count > 10);
            Assert.All(Steps(p), s => Assert.InRange(s, 0.01, 20.0));
            // Ends where it starts: the last point is one step before the first.
            Assert.Equal(0f, p[0].X);
            Assert.Equal(0f, p[0].Y);
            Assert.Equal(0f, p[0].Z);
        }

        [Fact]
        public void The_first_straight_runs_along_z_then_the_curves_turn_left()
        {
            List<DevTrackRules.Point> p = DevTrackRules.Path(200f, 0f, 50f);
            Assert.All(p.Where(q => q.S < 200f), q => { Assert.Equal(0f, q.X); Assert.Equal(1f, q.Dz); });
            // The far curve's middle at (-r, length + r), heading -x.
            DevTrackRules.Point top = p.OrderBy(q => Math.Abs(q.S - (200f + (float)Math.PI * 25f))).First();
            // The nearest sample lies within half a curve step (a few degrees) of the middle.
            Assert.InRange(top.X, -52.5f, -47.5f);
            Assert.InRange(top.Z, 249.5f, 250f);
            Assert.InRange(top.Dx, -1f, -0.99f);
            // The second straight at x = -2r, heading back.
            Assert.Contains(p, q => q.X == -100f && q.Dz == -1f);
            Assert.Equal(400f + 100f * (float)Math.PI, DevTrackRules.Lap(200f, 50f), 2);
        }

        [Theory]
        [InlineData(50f)]
        [InlineData(15f)]
        [InlineData(1000f)]
        public void The_curves_keep_their_radius(float radius)
        {
            List<DevTrackRules.Point> p = DevTrackRules.Path(100f, 0f, radius);
            foreach (DevTrackRules.Point q in p.Where(q => q.Z > 100f + 0.01f))
            {
                Assert.Equal(radius, Math.Sqrt((q.X + radius) * (q.X + radius) + (q.Z - 100f) * (q.Z - 100f)), 2);
            }
            foreach (DevTrackRules.Point q in p.Where(q => q.Z < -0.01f))
            {
                Assert.Equal(radius, Math.Sqrt((q.X + radius) * (q.X + radius) + q.Z * q.Z), 2);
            }
        }

        [Fact]
        public void Level_without_an_angle()
        {
            Assert.All(DevTrackRules.Path(500f, 0f, 40f), q => { Assert.Equal(0f, q.Y); Assert.Equal(0f, q.Grade); });
        }

        [Theory]
        [InlineData(10f)]
        [InlineData(-25f)]
        public void A_slope_climbs_on_the_first_straight_and_comes_down_on_the_second(float angle)
        {
            const float length = 400f;
            List<DevTrackRules.Point> p = DevTrackRules.Path(length, angle, 60f);
            float grade = (float)Math.Tan(angle * Math.PI / 180.0);
            float rise = DevTrackRules.Rise(length, angle);
            Assert.Equal(grade * (length - DevTrackRules.Transition), rise, 2);
            // The steepest point has the full grade; the curves are level, the far one at the top.
            Assert.Equal(Math.Abs(grade), p.Max(q => Math.Abs(q.Grade)), 3);
            Assert.All(p.Where(q => q.Z > length + 0.01f), q => { Assert.Equal(rise, q.Y, 3); Assert.Equal(0f, q.Grade); });
            Assert.All(p.Where(q => q.Z < -0.01f), q => Assert.Equal(0f, q.Y));
            // The grade changes gently: no step between neighbours above one transition step's worth.
            for (int i = 0; i < p.Count; i++)
            {
                DevTrackRules.Point a = p[i], b = p[(i + 1) % p.Count];
                Assert.InRange(Math.Abs(b.Grade - a.Grade), 0.0, Math.Abs(grade) * DevTrackRules.StraightStep / DevTrackRules.Transition + 1e-4);
            }
        }

        [Fact]
        public void The_height_follows_the_slope()
        {
            const float length = 300f, g = 0.2f;
            // Numerically: the height is the integral of the slope.
            double y = 0;
            const int n = 30000;
            for (int i = 0; i < n; i++)
            {
                float d = (i + 0.5f) * length / n;
                float t = DevTrackRules.Transition;
                double slope = d <= t ? g * d / t : d >= length - t ? g * (length - d) / t : g;
                y += slope * length / n;
                if (i % 1000 == 999) { Assert.Equal(y, DevTrackRules.Height((i + 1) * length / n, length, g), 2); }
            }
        }

        [Theory]
        [InlineData(0f, 0f, 15f, null)]
        [InlineData(10000f, 30f, 1000f, null)]
        [InlineData(-1f, 0f, 50f, "length")]
        [InlineData(10001f, 0f, 50f, "length")]
        [InlineData(100f, 31f, 50f, "angle")]
        [InlineData(100f, -31f, 50f, "angle")]
        [InlineData(100f, 0f, 14f, "radius")]
        [InlineData(100f, 0f, 1001f, "radius")]
        [InlineData(float.NaN, 0f, 50f, "length")]
        public void Values_outside_the_limits_are_refused(float length, float angle, float radius, string field)
        {
            string problem = DevTrackRules.Check(length, angle, radius);
            if (field == null) { Assert.Null(problem); }
            else { Assert.StartsWith(field + ":", problem); }
        }
    }
}
