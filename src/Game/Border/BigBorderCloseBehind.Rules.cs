namespace NorasJalopyMods
{
    // Pure geometry of Barrier closes behind the car (docs/game/border.md), engine-free so the
    // app-side tests can check it. Horizontal only (x, z): the gate plane stands upright.
    internal static class BigBorderCloseBehindRules
    {
        // The driving direction through the gate: the unit vector from the car (standing at the
        // window when the post releases it) to the gate. False when the two are too close to give one.
        public static bool Direction(float carX, float carZ, float gateX, float gateZ, out float nx, out float nz)
        {
            float dx = gateX - carX, dz = gateZ - carZ;
            float length = (float)System.Math.Sqrt(dx * dx + dz * dz);
            if (length < 0.01f) { nx = 0f; nz = 0f; return false; }
            nx = dx / length;
            nz = dz / length;
            return true;
        }

        // The distance of the box's corner least far along the direction (nx, nz) beyond the gate
        // plane through (px, pz); negative while any part of the box is before the plane.
        public static float NearestBeyond(float minX, float maxX, float minZ, float maxZ, float px, float pz, float nx, float nz)
        {
            float x = nx >= 0f ? minX : maxX;
            float z = nz >= 0f ? minZ : maxZ;
            return (x - px) * nx + (z - pz) * nz;
        }

        // Every corner of the box lies more than margin beyond the plane.
        public static bool Passed(float minX, float maxX, float minZ, float maxZ, float px, float pz, float nx, float nz, float margin)
        {
            return NearestBeyond(minX, maxX, minZ, maxZ, px, pz, nx, nz) > margin;
        }
    }
}
