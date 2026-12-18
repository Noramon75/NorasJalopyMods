namespace NorasJalopyMods
{
    // Catalog entry of BigHardUnpaidJack, compiled into the app and the game. A part of Hard+:
    // shown in the debug console build only, turned on and kept on by Hard+ and locked in Hard.
    internal static class BigHardUnpaidJackInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.HardUnpaidJack, Name = "Unpaid jack unusable", Tab = ModTab.Debug, Category = "Hard mode",
            Description = "A car jack that is still on the shop's shelf or in the basket cannot lift the car until it is paid for.",
            Help = "A part of Hard+, on whenever Hard+ is on and locked in Hard.\n\nThe game lets an unpaid jack lift the car; with this part the jack stays down until you have paid for it.",
            OnlyWith = ModKeys.HardMode,
            DebugOnly = true,
        };
    }
}
