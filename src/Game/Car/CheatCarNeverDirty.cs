using static NorasJalopyMods.ModLog;
namespace NorasJalopyMods
{
    // Car never dirty. Dirt is the alpha of dirt overlays on the car. It rises while driving on dirt
    // roads or grass (CarLogic.Update, rates "c * deltaTime"), in puddles (Director.<Wheel>Puddle
    // Splash/Glide fade the alphas up), and is restored from the save on load.
    public static class CheatCarNeverDirty
    {
        static bool? on;

        static bool On
        {
            get
            {
                if (on == null) { on = Settings.On(ModKeys.CarNeverDirty); }
                return on.Value;
            }
        }

        // The dirt rate per frame in CarLogic.Update.
        public static float Rate(float rate)
        {
            if (!On) { return rate; }
            if (rate != 0f) { Log(NorasJalopyMods.Level.Trace, "Car never dirty: no dirt from the road"); }
            return 0f;
        }

        // Start of each puddle method: true skips it.
        public static bool Skip()
        {
            if (!On) { return false; }
            Log(NorasJalopyMods.Level.Trace, "Car never dirty: no dirt from the puddle");
            return true;
        }

        // A dirt level loaded from the save: the car starts clean.
        public static float Level(float level) { return On ? 0f : level; }
    }
}
