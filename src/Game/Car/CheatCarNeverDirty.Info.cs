namespace NorasJalopyMods
{
    // Catalog entry of CheatCarNeverDirty, compiled into the app and the game (game side: Car/CheatCarNeverDirty.cs).
    internal static class CheatCarNeverDirtyInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.CarNeverDirty, Name = "Car never dirty", Tab = ModTab.Cheats, Category = "Cleaning",
            Description = "Prevents dirt from dirt roads, grass, and puddles, and cleans the car when a save is loaded.",
            Achievements = "Prevents: Proud Owner (clean dirt off the car 50 times).",
        };
    }
}
