namespace NorasJalopyMods
{
    // The rule of AI cars removed when stuck, engine-free for the tests: per AI car the seconds it has
    // been below StuckSpeed in a row; at RemoveAfter it goes.
    internal static class QolStuckTrafficRules
    {
        // SmartAICar.Speed (km/h) below which a car counts as stuck. The game's own removal needs a
        // speed of exactly 0, which a car pushing against a wall or rocking in a jam never reaches.
        internal const float StuckSpeed = 3f;

        // Seconds below StuckSpeed after which the car is removed.
        internal const float RemoveAfter = 30f;

        // The stuck time after a check step of the given seconds at the given speed: it grows while
        // the car is slow and starts again from 0 once it drives.
        public static float Next(float stuck, float speed, float step)
        {
            return speed < StuckSpeed ? stuck + step : 0f;
        }

        public static bool Removes(float stuck)
        {
            return stuck >= RemoveAfter;
        }
    }
}
