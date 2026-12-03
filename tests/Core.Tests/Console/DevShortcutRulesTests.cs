namespace NorasJalopyMods.Core.Tests
{
    public class DevShortcutRulesTests
    {
        [Fact]
        public void Every_command_line_is_run_in_its_order()
        {
            Assert.Equal(new[] { "tp car track", "mod HighAcceleration 3", "car speed 10" },
                DevShortcutRules.Commands("tp car track\r\nmod HighAcceleration 3\ncar speed 10"));
        }

        [Fact]
        public void Empty_lines_comments_and_surrounding_spaces_are_skipped()
        {
            Assert.Equal(new[] { "state", "car" },
                DevShortcutRules.Commands("# start\n\n   state  \r\n\t# car next\ncar\n\n"));
        }

        [Fact]
        public void A_byte_order_mark_in_front_of_the_first_line_is_ignored()
        {
            Assert.Equal(new[] { "state" }, DevShortcutRules.Commands("﻿state"));
            Assert.Empty(DevShortcutRules.Commands("﻿# only a comment"));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("\r\n  \n# nothing to run\n")]
        public void A_missing_or_empty_file_defines_no_shortcut(string text)
        {
            Assert.Empty(DevShortcutRules.Commands(text));
        }
    }
}
