using static NorasJalopyMods.ModLog;
namespace NorasJalopyMods
{
    // Sponge cleans with one wipe: a wipe with the sponge fades the dirt alpha of a part by 0.33
    // (Director.<Part>DirtDown); with the mod the part is clean after one wipe.
    public static class CheatSuperCleaner
    {
        static readonly ModSwitch super = new ModSwitch(ModKeys.SuperCleaner);

        // Result of "alpha - 0.33" in every Director.*DirtDown: 0 (clean) when Sponge cleans with one wipe is on.
        public static float Alpha(float alpha)
        {
            if (!super.On) { return alpha; }
            Log(Level.Info, "Sponge cleans with one wipe cleaned the part in one wipe");
            return 0f;
        }
    }
}
