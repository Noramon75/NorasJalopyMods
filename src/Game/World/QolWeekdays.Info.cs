namespace NorasJalopyMods
{
    // Catalog entry of QolWeekdays, compiled into the app and the game (game side: World/QolWeekdays.cs).
    internal static class QolWeekdaysInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.Weekdays, Name = "Weekdays", Tab = ModTab.QualityOfLife, Category = "World",
            Description = "Shows the weekday with the day, such as \"Monday (Day 1)\", at the top right of the screen and in the travel book.",
            Help = "Shows the weekday and the game's day counter as \"Monday (Day 1)\": at the top right of the screen (above the clock of Camera views: instruments in the views from outside the car) and in the travel book in place of its day line.\n\nThe weekday only follows the day counter: day 1 is a Monday, day 8 the next Monday. When the game shows day 0, that is the Sunday before day 1. Nothing in the game depends on the weekday.",
        };
    }
}
