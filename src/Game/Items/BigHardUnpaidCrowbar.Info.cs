namespace NorasJalopyMods
{
    // Catalog entry of BigHardUnpaidCrowbar, compiled into the app and the game. A part of Hard+:
    // shown in the debug console build only, turned on and kept on by Hard+ and locked in Hard.
    internal static class BigHardUnpaidCrowbarInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.HardUnpaidCrowbar, Name = "Unpaid crowbar unusable", Tab = ModTab.Debug, Category = "Hard mode",
            Description = "A crowbar that is still on the shop's shelf or in the basket cannot open a padlock until it is paid for.",
            Help = "A part of Hard+, on whenever Hard+ is on and locked in Hard.",
            OnlyWith = ModKeys.HardMode,
            DebugOnly = true,
        };
    }
}
