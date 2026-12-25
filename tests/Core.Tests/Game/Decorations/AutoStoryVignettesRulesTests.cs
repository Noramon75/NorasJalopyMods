using System.Linq;
using Xunit;

namespace NorasJalopyMods.Core.Tests
{
    public class AutoStoryVignettesRulesTests
    {
        [Theory]
        [InlineData(0, "N", "norasStoryN")]
        [InlineData(1, "H", "norasStoryH")]
        [InlineData(2, "H+", "norasStoryHPlus")]
        public void Every_difficulty_has_its_own_count(int hardLevel, string sign, string key)
        {
            int i = AutoStoryVignettesRules.IndexOf(hardLevel);
            Assert.Equal(sign, AutoStoryVignettesRules.Signs[i]);
            Assert.Equal(key, AutoStoryVignettesRules.Keys[i]);
        }

        [Fact]
        public void A_finished_story_without_any_count_belongs_to_Normal()
        {
            Assert.True(AutoStoryVignettesRules.CountsAsNormal(true, new[] { 0, 0, 0 }));
            Assert.False(AutoStoryVignettesRules.CountsAsNormal(false, new[] { 0, 0, 0 }));
            Assert.False(AutoStoryVignettesRules.CountsAsNormal(true, new[] { 0, 1, 0 }));
            Assert.False(AutoStoryVignettesRules.CountsAsNormal(true, new[] { 2, 0, 0 }));
        }

        [Theory]
        [InlineData("hard")]
        [InlineData("hardplus")]
        public void Hard_modes_reset_keeps_the_counts(string level)
        {
            Assert.Empty(BigHardModeRules.ResetKeys(level, 100).Select(k => k.Key).Intersect(AutoStoryVignettesRules.Keys));
        }

        // With a sheet of solid glyphs every text is a bar in its field.
        [Theory]
        [InlineData("N", 1)]
        [InlineData("H+", 999)]
        [InlineData("H", 12345)]
        public void Sign_and_number_stay_in_their_fields(string sign, int count)
        {
            byte[] sheet = Enumerable.Repeat((byte)255, AutoStoryVignettesRules.SheetWidth * AutoStoryVignettesRules.SheetHeight).ToArray();
            byte[] image = AutoStoryVignettesRules.Draw(sheet, sign, count);
            const int Size = AutoStoryVignettesRules.Size;
            Assert.Equal(Size * Size * 3, image.Length);
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    int at = (y * Size + x) * 3;
                    float gx = x * 548f / Size, gy = y * 548f / Size;
                    if (image[at] == 255) { Assert.True(gx > 175 && gx < 371 && gy > 60 && gy < 199, x + " " + y); }
                    if (image[at] == 25) { Assert.True(gx > 86 && gx < 461 && gy > 296 && gy < 495, x + " " + y); }
                }
            }
            Assert.Equal(255, image[(Size * 60 + Size / 2) * 3]);
            Assert.Equal(25, image[(Size * 185 + Size / 2) * 3]);
        }
    }
}
