namespace NorasJalopyMods
{
    // Catalog entry of EcoMondayEconomy, compiled into the app and the game (game side: Economy/EcoMondayEconomy.cs).
    internal static class EcoMondayEconomyInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.MondayEconomy, Name = "Economy changes on Mondays", Tab = ModTab.Economy, Category = "Economy",
            Description = "The economy level is rolled anew only for a new game and when a Monday begins, not every time the game starts at home.",
            Help = "The game rolls its economy level (1 to 5, the same for every country; it decides which goods are scarce or cheap where, see World info) whenever the game starts at home: a new game, coming home from a trip, or loading a save made at home.\n\nWith this mod a new game still rolls it, and after that it changes only when the day counter reaches a Monday: day 1, 8, 15, and so on (Weekdays shows the weekday). A Monday always brings a level other than the one before. That happens when you sleep in a bed, in a motel or at home, and the game's save after the night keeps the new level. Returning home through the pause menu counts no day and keeps the level. Loading a save keeps its level, also at home.\n\nShops that already stand keep their prices; shops spawned after the change use the new level.",
        };
    }
}
