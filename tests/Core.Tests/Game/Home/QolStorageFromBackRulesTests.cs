namespace NorasJalopyMods.Core.Tests
{
    public class QolStorageFromBackRulesTests
    {
        [Theory]
        [InlineData(-0.36f, 0)]
        [InlineData(0.17f, 0)]
        [InlineData(2.05f, 1)]
        [InlineData(2.57f, 1)]
        public void The_places_belong_to_the_box_on_their_side_of_the_tyres(float y, int box) => Assert.Equal(box, QolStorageFromBackRules.Box(y));

        [Fact]
        public void Turned_about_the_middle_the_first_row_takes_the_place_of_the_last()
        {
            float middle = QolStorageFromBackRules.Middle(-0.41f, 0.34f);
            Assert.Equal(0.34f, 2f * middle - -0.41f, 4);
            Assert.Equal(-0.41f, 2f * middle - 0.34f, 4);
        }
    }
}
