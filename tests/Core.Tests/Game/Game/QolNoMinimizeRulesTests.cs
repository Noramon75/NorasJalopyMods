using Rules = NorasJalopyMods.QolNoMinimizeRules;

namespace NorasJalopyMods.Core.Tests
{
    public class QolNoMinimizeRulesTests
    {
        const int Window = 0x1234;

        [Fact]
        public void The_engine_s_own_minimising_is_refused_every_time()
        {
            bool asked = false;
            Assert.True(Rules.Refuses(Rules.ChangeSize, Window, Rules.Minimize, ref asked));
            Assert.True(Rules.Refuses(Rules.ChangeSize, Window, Rules.Minimize, ref asked));
        }

        [Theory]
        [InlineData(Rules.MinimizeCommand)]
        [InlineData(Rules.MinimizeCommand | 2)]
        public void The_player_s_minimising_is_let_through_once(int command)
        {
            bool asked = false;
            Assert.False(Rules.Refuses(Rules.SystemCommand, command, 0, ref asked));
            Assert.False(Rules.Refuses(Rules.ChangeSize, Window, Rules.Minimize, ref asked));
            Assert.True(Rules.Refuses(Rules.ChangeSize, Window, Rules.Minimize, ref asked));
        }

        [Theory]
        [InlineData(Rules.ChangeSize, 9)]   // restored
        [InlineData(Rules.ChangeSize, 3)]   // maximized
        [InlineData(0, Rules.Minimize)]     // moved
        [InlineData(5, Rules.Minimize)]     // activated
        public void Nothing_else_is_refused(int code, int second)
        {
            bool asked = false;
            Assert.False(Rules.Refuses(code, Window, second, ref asked));
        }

        [Fact]
        public void Another_system_command_does_not_count_as_asking()
        {
            const int restore = 0xF120;
            bool asked = true;
            Rules.Refuses(Rules.SystemCommand, restore, 0, ref asked);
            Assert.True(Rules.Refuses(Rules.ChangeSize, Window, Rules.Minimize, ref asked));
        }

        [Theory]
        [InlineData("Progman", true)]
        [InlineData("WorkerW", true)]
        [InlineData("Notepad", false)]
        [InlineData("", false)]
        public void The_game_does_not_go_behind_the_desktop(string windowClass, bool desktop)
        {
            Assert.Equal(desktop, Rules.IsDesktop(windowClass));
        }
    }
}
