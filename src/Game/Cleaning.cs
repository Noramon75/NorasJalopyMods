namespace NorasJalopyMods
{
    // Sponge never runs out and Super cleaner. A wipe with the sponge (Sponge.Dirty) sends "Clean"
    // to the part (FrameDirt.Clean -> Director.<Part>DirtDown), which fades the dirt alpha by 0.33,
    // so a part needs three wipes; then the sponge loses one of its three uses (Sponge.cleanness).
    public static class Cleaning
    {
        static bool? sponge;
        static bool? super;

        // Replaces the constant 1 in "cleanness = cleanness - 1" in Sponge.Dirty.
        public static int SpongeCost()
        {
            if (sponge == null) { sponge = Settings.On(ModKeys.SpongeUnlimited); }
            if (!sponge.Value) { return 1; }
            Messages.Show(ModKeys.SpongeUnlimited, "Sponge never runs out: the sponge stays clean");
            return 0;
        }

        // Result of "alpha - 0.33" in every Director.*DirtDown: 0 (clean) when Super cleaner is on.
        public static float Alpha(float alpha)
        {
            if (super == null) { super = Settings.On(ModKeys.SuperCleaner); }
            if (!super.Value) { return alpha; }
            Messages.Show(ModKeys.SuperCleaner, "Super cleaner cleaned the part in one wipe");
            return 0f;
        }
    }
}
