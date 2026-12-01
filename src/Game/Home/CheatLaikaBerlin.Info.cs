namespace NorasJalopyMods
{
    // Catalog entry of CheatLaikaBerlin, compiled into the app and the game (game side: Home/CheatLaikaBerlin.cs).
    internal static class CheatLaikaBerlinInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.LaikaBerlin, Name = "Laika shop in Berlin", Tab = ModTab.Cheats, Category = "World access",
            Description = "Opens the closed Laika shop next to your home, with shopkeeper and full catalogue.",
            Help = "closed: as in the game.\nafter Turkey: the shop opens once the uncle's story is over (he leaves you in Istanbul).\nopen: the shop is open from the start.\n\nWhat you buy appears in front of the shop, as in the town shops.",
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
