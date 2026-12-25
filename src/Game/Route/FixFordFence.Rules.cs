using System;

namespace NorasJalopyMods
{
    // Fix: Stuck in the fence at the ford, the course of the wall (game side: Route/FixFordFence.cs).
    public static class FixFordFenceRules
    {
        public const string Piece = "CSFR_1-1_02";
        public const string Wall = "Cube_735";

        // The middle line of the wall in the space of the road piece (x, z in turn; half a world unit
        // each), from the main road along the track to the river. The track is on its right.
        internal static readonly float[] Line =
        {
            7.3f, 0.1f, 7.3f, -38.2f, 6.8f, -46.8f, 4.5f, -55.1f, 2.3f, -59.8f, 0.1f, -62.4f,
            -3.4f, -65.9f, -6.5f, -68.1f, -10.3f, -70.0f, -14.2f, -71.6f, -18.8f, -72.8f, -22.6f, -73.7f,
            -26.9f, -74.7f, -30.8f, -75.4f, -36.0f, -77.0f, -38.5f, -78.6f, -40.8f, -82.3f, -41.4f, -86.3f,
            -41.5f, -92.2f, -39.9f, -99.0f, -38.1f, -102.5f, -35.8f, -104.9f, -31.1f, -107.1f, -14.9f, -112.8f,
            -7.4f, -116.5f, -0.5f, -121.4f, 5.5f, -127.8f, 10.9f, -134.5f, 18.0f, -139.0f, 25.9f, -142.3f,
            33.9f, -144.8f, 42.5f, -146.3f, 76.6f, -145.6f, 85.0f, -145.4f, 93.4f, -146.1f, 97.5f, -147.6f,
            101.1f, -149.8f, 104.8f, -152.5f, 107.9f, -155.3f, 112.0f, -160.2f, 115.3f, -166.6f, 118.0f, -175.7f,
            119.3f, -182.4f, 119.7f, -187.7f, 118.5f, -195.0f, 116.1f, -202.8f, 115.2f, -206.5f, 140.8f, -206.2f,
        };

        // Half of the game's wall, half of the new one, and how far each stretch reaches into the next.
        const float OldHalf = 0.32f;
        public const float Half = 0.65f;
        const float Overlap = 0.3f;

        public static int Stretches { get { return Line.Length / 2 - 1; } }

        // One stretch as a box: its middle, its direction as an angle about the vertical axis in
        // degrees (0 along z, 90 along x), and its length. The side to the track stays where the game's
        // wall has it; the box is thicker to the other side only.
        public static void Stretch(int index, out float x, out float z, out float angle, out float length)
        {
            int i = index * 2;
            float dx = Line[i + 2] - Line[i], dz = Line[i + 3] - Line[i + 1];
            float run = (float)Math.Sqrt(dx * dx + dz * dz);
            float outward = Half - OldHalf;
            x = (Line[i] + Line[i + 2]) / 2f - dz / run * outward;
            z = (Line[i + 1] + Line[i + 3]) / 2f + dx / run * outward;
            angle = (float)(Math.Atan2(dx, dz) * 180.0 / Math.PI);
            length = run + 2f * Overlap;
        }
    }
}
