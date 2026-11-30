using static NorasJalopyMods.ModLog;
namespace NorasJalopyMods
{
    // Super cleaner: a wipe with the sponge fades the dirt alpha of a part by 0.33
    // (Director.<Part>DirtDown); with the mod the part is clean after one wipe.
    public static class CheatSuperCleaner
    {
        static bool? super;

        // Result of "alpha - 0.33" in every Director.*DirtDown: 0 (clean) when Super cleaner is on.
        public static float Alpha(float alpha)
        {
            if (super == null) { super = Settings.On(ModKeys.SuperCleaner); }
            if (!super.Value) { return alpha; }
            Log(Level.Info, "Super cleaner cleaned the part in one wipe");
            return 0f;
        }
    }
}
