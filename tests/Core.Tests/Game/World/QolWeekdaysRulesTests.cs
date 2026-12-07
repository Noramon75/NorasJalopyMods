namespace NorasJalopyMods.Core.Tests
{
    public class QolWeekdaysRulesTests
    {
        [Theory]
        [InlineData(1, "Monday")]
        [InlineData(2, "Tuesday")]
        [InlineData(3, "Wednesday")]
        [InlineData(4, "Thursday")]
        [InlineData(5, "Friday")]
        [InlineData(6, "Saturday")]
        [InlineData(7, "Sunday")]
        [InlineData(8, "Monday")]
        [InlineData(62, "Saturday")]
        public void Day_one_is_a_monday_and_the_week_repeats(int day, string weekday)
        {
            Assert.Equal(weekday, QolWeekdaysRules.Weekday(day));
        }

        [Fact]
        public void Day_zero_is_the_sunday_before_day_one()
        {
            Assert.Equal("Sunday", QolWeekdaysRules.Weekday(0));
            Assert.Equal("Saturday", QolWeekdaysRules.Weekday(-1));
        }

        [Theory]
        [InlineData(1, true)]
        [InlineData(8, true)]
        [InlineData(155, true)]
        [InlineData(0, false)]
        [InlineData(2, false)]
        [InlineData(7, false)]
        [InlineData(-6, true)]
        public void Mondays_are_day_one_and_every_seventh_day_after(int day, bool monday)
        {
            Assert.Equal(monday, QolWeekdaysRules.IsMonday(day));
            Assert.Equal(monday, QolWeekdaysRules.Weekday(day) == "Monday");
        }

        [Fact]
        public void The_text_names_the_weekday_and_the_day()
        {
            Assert.Equal("Monday (Day 1)", QolWeekdaysRules.Text(1));
            Assert.Equal("Sunday (Day 0)", QolWeekdaysRules.Text(0));
            Assert.Equal("Monday (Day 100003)", QolWeekdaysRules.Text(100003));
        }
    }
}
