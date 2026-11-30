namespace NorasJalopyMods
{
    // Weather (docs/game/world.md): which weathers can occur. The game rolls 0..100 per route against
    // four ascending thresholds (sun, fog, light rain, heavy rain): sun if roll <= sun, fog up to
    // fog, light rain up to light, heavy rain up to heavy. Engine-free so the app-side tests can
    // check it.
    internal static class CheatWeatherRules
    {
        public const int Sun = 0, Fog = 1, LightRain = 2, HeavyRain = 3;
        public static readonly string[] Names = { "sun", "fog", "light rain", "heavy rain" };
        const int Rolls = 101;   // 0..100

        // New thresholds that leave out the weathers not allowed and share the rolls among the
        // allowed ones in the proportion the game gives them on this level; allowed weathers the
        // game never rolls here (for example heavy rain on the first level) get an equal share
        // when no allowed weather has a share. The last allowed band ends at 100, so every roll
        // matches. Returns null when all are allowed (the game's thresholds stay) or none is.
        public static int[] Thresholds(int[] game, bool[] allowed)
        {
            int count = 0;
            for (int i = 0; i < 4; i++) { if (allowed[i]) { count++; } }
            if (count == 0 || count == 4) { return null; }

            var width = new float[4];
            float total = 0f;
            int previous = -1;
            for (int i = 0; i < 4; i++)
            {
                int w = game[i] - previous;
                if (w < 0) { w = 0; }
                if (game[i] > previous) { previous = game[i]; }
                width[i] = allowed[i] ? w : 0f;
                total += width[i];
            }
            if (total <= 0f)
            {
                for (int i = 0; i < 4; i++) { width[i] = allowed[i] ? 1f : 0f; }
                total = count;
            }

            var result = new int[4];
            float cumulative = 0f;
            int last = -1;
            for (int i = 0; i < 4; i++)
            {
                cumulative += width[i];
                last = (int)System.Math.Round(cumulative / total * Rolls) - 1;
                result[i] = last;
            }
            // Rounding: the last allowed band always reaches 100; bands after it stay empty.
            for (int i = 3; i >= 0; i--)
            {
                if (!allowed[i]) { continue; }
                for (int j = i; j < 4; j++) { result[j] = Rolls - 1; }
                break;
            }
            return result;
        }
    }
}
