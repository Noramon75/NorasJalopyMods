using System.Collections.Generic;
using System.Globalization;

namespace NorasJalopyMods
{
    // Engine-free rules of World info (game side: World/QolInfoText.cs): the ground area of a town.
    internal static class QolInfoTextRules
    {
        // Units added around the town's outer points (streets, gate, motel), so the buildings along
        // the outer streets and the courtyard count as the town too (the player is 4.4 units tall).
        public const float TownMargin = 30f;

        // The rectangle (x and z, world units) around the given points, widened by the margin;
        // null without points.
        public static Area Around(IList<float[]> points, float margin)
        {
            if (points == null || points.Count == 0) { return null; }
            var area = new Area { MinX = points[0][0], MaxX = points[0][0], MinZ = points[0][1], MaxZ = points[0][1] };
            foreach (float[] p in points)
            {
                if (p[0] < area.MinX) { area.MinX = p[0]; }
                if (p[0] > area.MaxX) { area.MaxX = p[0]; }
                if (p[1] < area.MinZ) { area.MinZ = p[1]; }
                if (p[1] > area.MaxZ) { area.MaxZ = p[1]; }
            }
            area.MinX -= margin; area.MaxX += margin; area.MinZ -= margin; area.MaxZ += margin;
            return area;
        }

        public sealed class Area
        {
            public float MinX, MaxX, MinZ, MaxZ;

            public bool Contains(float x, float z) => x >= MinX && x <= MaxX && z >= MinZ && z <= MaxZ;

            public override string ToString() => "x " + N(MinX) + ".." + N(MaxX) + ", z " + N(MinZ) + ".." + N(MaxZ);

            static string N(float v) => v.ToString("0", CultureInfo.InvariantCulture);
        }
    }
}
