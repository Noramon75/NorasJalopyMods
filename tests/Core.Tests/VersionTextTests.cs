namespace NorasJalopyMods.Core.Tests
{
    // Version texts of the title and of the installed mod file.
    public class VersionTextTests
    {
        [Theory]
        [InlineData("2.3.0-prev", "2.3-prev")]
        [InlineData("2.3.0-prev+0123abcd", "2.3-prev")]
        [InlineData("2.2.0", "2.2")]
        [InlineData("2.2.1", "2.2.1")]
        [InlineData("", null)]
        [InlineData(null, null)]
        [InlineData("not a version", null)]
        public void Short_shows_major_minor_patch_when_set_and_suffix(string informational, string expected)
        {
            Assert.Equal(expected, VersionText.Short(informational));
        }

        [Theory]
        [InlineData("2.3.0-prev", "2.3.0.191", "2.3-prev, build 191")]
        [InlineData("2.3.0-prev", "2.3.0.0", "2.3-prev")]
        // A development build of the mod assembly before the file version carried the app version.
        [InlineData("2.3.0-prev", "2.0.0.0", "2.3-prev")]
        [InlineData("2.2.0", null, "2.2")]
        [InlineData(null, "2.3.0.191", "2.x")]
        [InlineData("", "2.0.0.0", "2.x")]
        public void OfFile_adds_the_build_number_of_a_package_build(string product, string file, string expected)
        {
            Assert.Equal(expected, VersionText.OfFile(product, file));
        }

        [Theory]
        [InlineData("2.3.0-prev", "2.3.0.193", "debug console", "2.3-prev, build 193, debug console")]
        [InlineData(null, null, "debug console", "2.x, debug console")]
        [InlineData("2.3.0-prev", "2.3.0.193", "", "2.3-prev, build 193")]
        public void OfFile_marks_the_debug_mod_assembly(string product, string file, string comment, string expected)
        {
            Assert.Equal(expected, VersionText.OfFile(product, file, comment));
        }
    }
}
