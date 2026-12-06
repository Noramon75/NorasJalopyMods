using System.Linq;

namespace NorasJalopyMods.Core.Tests
{
    public class FixNewGameSaveRulesTests
    {
        [Fact]
        public void Keys_are_unique()
        {
            Assert.Equal(FixNewGameSaveRules.Keys.Length, FixNewGameSaveRules.Keys.Distinct().Count());
        }

        [Theory]
        [InlineData("masterVolume")]
        [InlineData("musicVolume")]
        [InlineData("effectsVolume")]
        [InlineData("mouseSensitivity")]
        [InlineData("fov")]
        [InlineData("resolutionX")]
        [InlineData("qualityState")]
        [InlineData("aiCount")]
        [InlineData("padInput")]
        [InlineData("keyboardInputs.txt")]
        [InlineData("odometerTotalDistance")]
        [InlineData("uncleTutorialCompleted")]
        public void Settings_and_kept_keys_stay(string key)
        {
            Assert.DoesNotContain(key, FixNewGameSaveRules.Keys);
        }

        [Theory]
        [InlineData("footStepsCounter")]
        [InlineData("cleanedTimes")]
        [InlineData("carEnginePurist")]
        [InlineData("rrTyrePurist")]
        [InlineData("plateStringID")]
        public void Old_game_state_is_cleared(string key)
        {
            Assert.Contains(key, FixNewGameSaveRules.Keys);
        }
    }
}
