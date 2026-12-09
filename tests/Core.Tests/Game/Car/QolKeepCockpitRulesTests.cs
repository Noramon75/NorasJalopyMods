using System.Collections.Generic;

namespace NorasJalopyMods.Core.Tests
{
    public class QolKeepCockpitRulesTests
    {
        static KeyValuePair<string, bool> S(string name, bool value) => new KeyValuePair<string, bool>(name, value);

        [Fact]
        public void Saved_states_read_back_unchanged()
        {
            string value = QolKeepCockpitRules.Format(new[]
            {
                S(QolKeepCockpitRules.DriverWindow, true), S(QolKeepCockpitRules.PassengerWindow, false),
                S(QolKeepCockpitRules.MirrorPrefix + "WingMirror", true), S(QolKeepCockpitRules.MirrorPrefix + "Mirror L Sunguard", false),
            });
            Assert.Equal("window.driver=1;window.passenger=0;mirror.WingMirror=1;mirror.Mirror L Sunguard=0", value);
            var states = QolKeepCockpitRules.Parse(value);
            Assert.Equal(4, states.Count);
            Assert.True(states[QolKeepCockpitRules.DriverWindow]);
            Assert.False(states[QolKeepCockpitRules.PassengerWindow]);
            Assert.True(states["mirror.WingMirror"]);
            Assert.False(states["mirror.Mirror L Sunguard"]);
        }

        [Fact]
        public void Names_that_would_break_the_format_are_left_out()
        {
            Assert.Equal("a=1", QolKeepCockpitRules.Format(new[] { S("a", true), S("b;c", true), S("d=e", false), S("", true), S(null, true) }));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(";;")]
        [InlineData("=1;x;y=2;z=")]
        public void Missing_or_damaged_values_give_no_states(string value)
        {
            Assert.Empty(QolKeepCockpitRules.Parse(value));
        }

        [Fact]
        public void Damaged_entries_are_skipped_and_a_repeated_name_keeps_its_last_value()
        {
            var states = QolKeepCockpitRules.Parse("window.driver=1;bad;window.driver=0;mirror.WingMirror=yes;mirror.Mirror R Sunguard=1");
            Assert.Equal(2, states.Count);
            Assert.False(states["window.driver"]);
            Assert.True(states["mirror.Mirror R Sunguard"]);
        }
    }
}
