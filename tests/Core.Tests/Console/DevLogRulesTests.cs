namespace NorasJalopyMods.Core.Tests
{
    public class DevLogRulesTests
    {
        static DevLogRules Filled(int entries, string text = "line")
        {
            var log = new DevLogRules();
            for (int i = 0; i < entries; i++) { log.Add(text); }
            log.Measure(100f, _ => 10f);
            return log;
        }

        [Fact]
        public void The_oldest_entries_go_with_all_their_lines()
        {
            var log = new DevLogRules();
            log.Add("> help\nfirst\nsecond");
            for (int i = 0; i < DevLogRules.MaxEntries; i++) { log.Add("entry " + i); }
            Assert.Equal(DevLogRules.MaxEntries, log.Entries);
            Assert.Equal(DevLogRules.MaxEntries, log.Lines);
            Assert.Equal("entry 0", log[0]);
        }

        [Fact]
        public void The_newest_line_ends_at_the_lower_edge_of_the_view()
        {
            var log = Filled(20);
            Assert.Equal(150f, log.Offset(50f));
            log.Add("one more");
            log.Measure(100f, _ => 10f);
            Assert.Equal(160f, log.Offset(50f));
        }

        [Fact]
        public void A_log_shorter_than_the_view_starts_at_its_top() => Assert.Equal(0f, Filled(3).Offset(50f));

        [Fact]
        public void Scrolled_up_the_view_stays_while_lines_are_added()
        {
            var log = Filled(20);
            log.ScrollBy(-30f, 50f);
            Assert.False(log.Following);
            log.Add("one more");
            log.Measure(100f, _ => 10f);
            Assert.Equal(120f, log.Offset(50f));
        }

        [Fact]
        public void Scrolled_up_the_view_stays_on_its_lines_when_old_ones_go()
        {
            var log = Filled(DevLogRules.MaxEntries);
            log.ScrollTo(1000f, 50f);
            log.Add("one more");
            log.Measure(100f, _ => 10f);
            Assert.Equal(990f, log.Offset(50f));
            Assert.Equal(DevLogRules.MaxEntries * 10f, log.Height);
        }

        [Fact]
        public void Scrolling_stops_at_both_ends_and_follows_again_at_the_lower_one()
        {
            var log = Filled(20);
            log.ScrollBy(-1000f, 50f);
            Assert.Equal(0f, log.Offset(50f));
            log.ScrollBy(1000f, 50f);
            Assert.Equal(150f, log.Offset(50f));
            Assert.True(log.Following);
        }

        [Fact]
        public void A_new_width_measures_every_line_again()
        {
            var log = Filled(20);
            log.Measure(50f, _ => 20f);
            Assert.Equal(400f, log.Height);
        }

        [Theory]
        [InlineData(0f, 0)]
        [InlineData(9f, 0)]
        [InlineData(10f, 1)]
        [InlineData(155f, 15)]
        [InlineData(1000f, 19)]
        public void The_first_visible_line_is_the_one_the_offset_cuts(float offset, int line) => Assert.Equal(line, Filled(20).LineAt(offset));

        [Fact]
        public void An_empty_log_has_no_height()
        {
            var log = new DevLogRules();
            log.Measure(100f, _ => 10f);
            Assert.Equal(0f, log.Height);
            Assert.Equal(0, log.LineAt(0f));
        }
    }
}
