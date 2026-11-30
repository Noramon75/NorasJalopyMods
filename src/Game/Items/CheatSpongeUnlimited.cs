using static NorasJalopyMods.ModLog;
namespace NorasJalopyMods
{
    // Sponge never runs out. A wipe with the sponge (Sponge.Dirty) sends "Clean"
    // to the part (FrameDirt.Clean -> Director.<Part>DirtDown), which fades the dirt alpha by 0.33,
    // so a part needs three wipes; then the sponge loses one of its three uses (Sponge.cleanness).
    public static class CheatSpongeUnlimited
    {
        static bool? sponge;

        // Replaces the constant 1 in "cleanness = cleanness - 1" in Sponge.Dirty.
        public static int SpongeCost()
        {
            if (sponge == null) { sponge = Settings.On(ModKeys.SpongeUnlimited); }
            if (!sponge.Value) { return 1; }
            Log(Level.Info, "Sponge never runs out: the sponge stays clean");
            return 0;
        }
    }
}
