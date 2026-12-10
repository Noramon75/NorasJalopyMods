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
                S(QolKeepCockpitRules.MirrorPrefix + "WingMirror", true), S(QolKeepCockpitRules.MirrorPrefix + "L_Sunguard", false),
            });
            Assert.Equal("window.driver=1;window.passenger=0;mirror.WingMirror=1;mirror.L_Sunguard=0", value);
            var states = QolKeepCockpitRules.Parse(value);
            Assert.Equal(4, states.Count);
            Assert.True(states[QolKeepCockpitRules.DriverWindow]);
            Assert.False(states[QolKeepCockpitRules.PassengerWindow]);
            Assert.True(states["mirror.WingMirror"]);
            Assert.False(states["mirror.L_Sunguard"]);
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
            var states = QolKeepCockpitRules.Parse("window.driver=1;bad;window.driver=0;mirror.WingMirror=yes;mirror.R_Sunguard=1");
            Assert.Equal(2, states.Count);
            Assert.False(states["window.driver"]);
            Assert.True(states["mirror.R_Sunguard"]);
        }

        [Fact]
        public void One_state_is_set_and_everything_else_stays()
        {
            const string value = "window.driver=1;future.thing=7;mirror.L_Sunguard=0;;junk";
            Assert.Equal("window.driver=0;future.thing=7;mirror.L_Sunguard=0;;junk", QolKeepCockpitRules.WithState(value, "window.driver", false));
            Assert.Equal(value + ";window.passenger=1", QolKeepCockpitRules.WithState(value, "window.passenger", true));
            Assert.Equal("window.passenger=1", QolKeepCockpitRules.WithState(null, "window.passenger", true));
            Assert.Equal("a=1;b=0;a=1", QolKeepCockpitRules.WithState("a=0;b=0;a=0", "a", true));
            Assert.Throws<System.ArgumentException>(() => QolKeepCockpitRules.WithState(value, "a;b", true));
        }
}
}
