namespace NorasJalopyMods
{
    // Catalog entry of CheatMotelGuestMoney, compiled into the app and the game (game side: Motel/CheatMotelGuestMoney.cs).
    internal static class CheatMotelGuestMoneyInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.MotelGuestMoney, Name = "Motel guests give money", Tab = ModTab.Cheats, Category = "Motel",
            Description = "Controls whether motel guests slide money under the door when you knock.",
            Options =
            {
                new ModOption("game", "at random", 1, SwitchTone.Partial),
                new ModOption("always", "always", 2, SwitchTone.On),
                new ModOption("never", "never", 0, SwitchTone.Red),
            },
            // Applies to what is generated afterwards: the guests are rolled when the motel is set up.
            Applies = ModApplies.NextGeneration,
        };
    }
}
