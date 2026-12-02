using System;
using System.Collections.Generic;

namespace NorasJalopyMods
{
    // The centre line of the test track (DevTrack): an oval of two straights of the given length and
    // two half circles of the given radius, counter-clockwise seen from above (the curves turn left).
    // In the track's own coordinates: the first straight runs from the origin along +z at x = 0, the
    // first curve turns about (-radius, ., length) to the second straight at x = -2 * radius, which
    // runs back along -z, and the second curve about (-radius, ., 0) returns to the origin.
    // With an angle the first straight climbs and the second one descends by the same height; the
    // curves are level (the far one at the top, the near one at the bottom), so the loop closes. The
    // slope starts and ends gently: over a transition at each end of a straight it grows from 0 to
    // tan(angle) and back (a vertical curve), so the car does not hit a kink.
    // Linked into the tests; no Unity calls.
    internal static class DevTrackRules
    {
        internal const float MinLength = 0f;
        internal const float MaxLength = 10000f;
        // The road reaches this far to each side of the centre line (rails at its edges).
        internal const float HalfWidth = 12f;
        internal const float MinRadius = 15f;
        internal const float MaxRadius = 1000f;
        internal const float DefaultRadius = 50f;
        internal const float MaxAngle = 30f;
        // Sample spacing along a straight, finer in its transitions; along a curve CurveStep on the
        // outer edge (radius + OuterEdge), but no more than one sample per degree (a wide curve then
        // deviates from its chords by a few centimetres and stays well below Unity's 65000 vertices).
        internal const float StraightStep = 10f;
        internal const float TransitionStep = 2.5f;
        internal const float Transition = 25f;
        internal const float CurveStep = 4f;
        internal const float OuterEdge = HalfWidth;

        internal struct Point
        {
            // Position in the track's coordinates; Dx, Dz the horizontal unit direction of travel;
            // Grade the slope (rise per horizontal unit) there; S the horizontal distance from the start.
            public float X, Y, Z, Dx, Dz, Grade, S;
        }

        // A reason when the values do not make a track, else null.
        internal static string Check(float length, float angle, float radius)
        {
            if (float.IsNaN(length) || length < MinLength || length > MaxLength) { return "length: 0 to 10000 (units of each straight, about metres)"; }
            if (float.IsNaN(angle) || angle < -MaxAngle || angle > MaxAngle) { return "angle: -30 to 30 degrees (the first straight uphill for a positive angle)"; }
            if (float.IsNaN(radius) || radius < MinRadius || radius > MaxRadius) { return "radius: 15 to 1000 (units, of the curves' centre line)"; }
            return null;
        }

        // The height the first straight climbs.
        internal static float Rise(float length, float angle)
        {
            float t = TransitionOf(length);
            return Grade(angle) * (length - t);
        }

        // The closed centre line, once round, without repeating the first point at the end.
        internal static List<Point> Path(float length, float angle, float radius)
        {
            var points = new List<Point>();
            float g = Grade(angle);
            float rise = Rise(length, angle);
            float s = 0f;
            // The first straight, climbing.
            foreach (float d in StraightSamples(length))
            {
                points.Add(new Point { X = 0f, Y = Height(d, length, g), Z = d, Dx = 0f, Dz = 1f, Grade = Slope(d, length, g), S = s + d });
            }
            s += length;
            // The far curve, level at the top.
            AddCurve(points, -radius, length, radius, 0f, rise, s);
            s += (float)Math.PI * radius;
            // The second straight, descending.
            foreach (float d in StraightSamples(length))
            {
                points.Add(new Point { X = -2f * radius, Y = rise - Height(d, length, g), Z = length - d, Dx = 0f, Dz = -1f, Grade = -Slope(d, length, g), S = s + d });
            }
            s += length;
            // The near curve, level at the bottom.
            AddCurve(points, -radius, 0f, radius, (float)Math.PI, 0f, s);
            return points;
        }

        // The whole length of the centre line, measured horizontally.
        internal static float Lap(float length, float radius)
        {
            return 2f * length + 2f * (float)Math.PI * radius;
        }

        static float Grade(float angle) { return (float)Math.Tan(angle * Math.PI / 180.0); }

        static float TransitionOf(float length) { return Math.Min(Transition, length / 2f); }

        // The height along the first straight at distance d: the slope rises linearly from 0 to g
        // over the transition, stays g, and falls back to 0 over the last transition.
        internal static float Height(float d, float length, float g)
        {
            float t = TransitionOf(length);
            if (t <= 0f) { return 0f; }
            if (d <= t) { return g * d * d / (2f * t); }
            if (d >= length - t) { float r = length - d; return g * (length - t) - g * r * r / (2f * t); }
            return g * (t / 2f + d - t);
        }

        static float Slope(float d, float length, float g)
        {
            float t = TransitionOf(length);
            if (t <= 0f) { return 0f; }
            if (d <= t) { return g * d / t; }
            if (d >= length - t) { return g * (length - d) / t; }
            return g;
        }

        // Distances along a straight from 0 up to, but not including, its end.
        static IEnumerable<float> StraightSamples(float length)
        {
            float t = TransitionOf(length);
            float d = 0f;
            while (d < length - 0.001f)
            {
                yield return d;
                bool inTransition = d < t - 0.001f || d >= length - t - 0.001f;
                float step = inTransition ? TransitionStep : StraightStep;
                // Not past the start of the last transition, nor past the end.
                float next = d + step;
                if (!inTransition && next > length - t) { next = length - t; }
                if (inTransition && d < t && next > t) { next = t; }
                d = next;
            }
        }

        // A half circle about (cx, cz), from angle a0 (0: the point at +x of the centre) turning left by
        // 180 degrees, at height y; the end point is left out (the next piece starts there).
        static void AddCurve(List<Point> points, float cx, float cz, float radius, float a0, float y, float s0)
        {
            double step = Math.Max(CurveStep / (radius + OuterEdge), Math.PI / 180.0);
            int n = Math.Max(2, (int)Math.Ceiling(Math.PI / step));
            for (int i = 0; i < n; i++)
            {
                double a = a0 + Math.PI * i / n;
                points.Add(new Point
                {
                    X = cx + radius * (float)Math.Cos(a),
                    Y = y,
                    Z = cz + radius * (float)Math.Sin(a),
                    // Counter-clockwise: the direction is the derivative of (cos a, sin a).
                    Dx = -(float)Math.Sin(a),
                    Dz = (float)Math.Cos(a),
                    Grade = 0f,
                    S = s0 + (float)(radius * Math.PI * i / n),
                });
            }
        }
    }
}
