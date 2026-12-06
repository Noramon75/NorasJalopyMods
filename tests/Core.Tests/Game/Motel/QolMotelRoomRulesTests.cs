using System.Linq;

namespace NorasJalopyMods.Core.Tests
{
    public class QolMotelRoomRulesTests
    {
        [Theory]
        [InlineData("1a", 0)]
        [InlineData("1B", 1)]
        [InlineData("2a", 2)]
        [InlineData("2b", 3)]
        [InlineData(" 2c ", 4)]
        [InlineData("game", -1)]
        [InlineData("3a", -1)]
        [InlineData("1", -1)]
        [InlineData("", -1)]
        [InlineData(null, -1)]
        public void A_value_gives_the_room_index_or_the_games_roll(string value, int expected)
        {
            Assert.Equal(expected, QolMotelRoomRules.Index(value));
        }

        [Fact]
        public void The_catalog_offers_the_game_and_every_room_in_the_games_order()
        {
            ModInfo mod = ModCatalog.Current.Find(ModKeys.MotelRoom);
            Assert.True(mod.SwitchWithList);
            Assert.Equal(new[] { "game" }.Concat(QolMotelRoomRules.Rooms), mod.Options.Select(o => o.Value));
            Assert.Equal(new[] { "game", "1A", "1B", "2A", "2B", "2C" }, mod.Options.Select(o => o.Label));
        }
    }
}
