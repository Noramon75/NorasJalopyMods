namespace NorasJalopyMods
{
    // Catalog entry of CheatLaikaBerlin, compiled into the app and the game (game side: Home/CheatLaikaBerlin.cs).
    internal static class CheatLaikaBerlinInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.LaikaBerlin, Name = "Laika shop in Berlin", Tab = ModTab.Cheats, Category = "Home",
            Description = "Opens the closed Laika shop next to your home.",
            Help = "closed: the shop stays closed.\nafter Turkey: it opens once the uncle's story is over.\nopen: it is open from the start.\n\nWhat you buy appears in front of the shop.",
            Options =
            {
                new ModOption("game", "closed", 0, SwitchTone.Off),
                new ModOption("turkey", "after Turkey", 1, SwitchTone.Partial),
                new ModOption("always", "open", 2, SwitchTone.On),
            },
            Applies = ModApplies.NextScene,
        };
    }
}
