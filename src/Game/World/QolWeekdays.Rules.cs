using System.Globalization;

namespace NorasJalopyMods
{
    // Engine-free rules of Weekdays (game side: World/QolWeekdays.cs): the weekday of a day of the
    // game's day counter (Director.daysPassed) and the text that shows it.
    internal static class QolWeekdaysRules
    {
        static readonly string[] Names = { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" };

        // Day 1 is a Monday. The game can also show day 0; the same cycle makes it the Sunday
        // before day 1.
        public static string Weekday(int day)
        {
            return Names[((day - 1) % 7 + 7) % 7];
        }

        // "Monday (Day 1)".
        public static string Text(int day)
        {
            return Weekday(day) + " (Day " + day.ToString(CultureInfo.InvariantCulture) + ")";
        }
    }
}
