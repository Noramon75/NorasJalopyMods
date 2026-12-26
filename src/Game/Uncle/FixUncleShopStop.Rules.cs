namespace NorasJalopyMods
{
    // Fix: Uncle gets out at the shop, where he gets out and when he hangs (game side:
    // Uncle/FixUncleShopStop.cs).
    public static class FixUncleShopStopRules
    {
        // The motel's plot in the space of its parking trigger (MotelLogic.parkingTrigger; x along the
        // street, y away from it, half a world unit each): 30 x 30 around (0, 7), and the street in
        // front of it, 9 of the 10 units to the plot across the narrowest street (Bulgaria).
        const float HalfWidth = 16f, Back = 23f, Front = -17f;

        public static bool AtMotel(float x, float y)
        {
            return x >= -HalfWidth && x <= HalfWidth && y >= Front && y <= Back;
        }

        // Whether he hangs on his way: this long without getting on, away from his goal.
        public const float HangSeconds = 6f;
        const float Arrived = 4f;

        public static bool Hangs(float secondsWithoutProgress, float toGoal)
        {
            return secondsWithoutProgress >= HangSeconds && toGoal > Arrived;
        }
    }
}
