namespace NorasJalopyMods
{
    // Catalog entry of QolWeekdays, compiled into the app and the game (game side: World/QolWeekdays.cs).
    internal static class QolWeekdaysInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.Weekdays, Name = "Weekdays", Tab = ModTab.QualityOfLife, Category = "World",
            Description = "Shows the weekday with the day, such as \"Monday (Day 1)\", at the top right of the screen and in the travel book.",
            Help = "Day 1 is a Monday. Only Economy changes on Mondays depends on the weekday.",
        };
    }
}
