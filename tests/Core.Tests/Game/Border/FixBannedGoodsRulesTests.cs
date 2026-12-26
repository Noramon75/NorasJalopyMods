using System.Linq;

namespace NorasJalopyMods.Core.Tests
{
    public class FixBannedGoodsRulesTests
    {
        static int[] Row(int state, int slots) => Enumerable.Range(0, slots).Select(s => FixBannedGoodsRules.Banned(s, state)).ToArray();

        static int[] Column(int slot) => Enumerable.Range(1, FixBannedGoodsRules.States).Select(st => FixBannedGoodsRules.Banned(slot, st)).ToArray();

        [Fact]
        public void Slots_0_to_5_form_a_latin_square()
        {
            for (int state = 1; state <= 6; state++) { Assert.Equal(Enumerable.Range(0, 6), Row(state, 6).OrderBy(g => g)); }
            for (int slot = 0; slot <= 5; slot++) { Assert.Equal(Enumerable.Range(0, 6), Column(slot).OrderBy(g => g)); }
        }

        [Fact]
        public void Slot_6_has_every_good_once_and_differs_from_slot_5()
        {
            Assert.Equal(Enumerable.Range(0, 6), Column(6).OrderBy(g => g));
            for (int state = 1; state <= 6; state++) { Assert.NotEqual(FixBannedGoodsRules.Banned(5, state), FixBannedGoodsRules.Banned(6, state)); }
        }

        [Theory]
        // Slots 5 and 6 as decided per state (Al 0, Ph 1, Co 2, Te 3, To 4, Me 5).
        [InlineData(1, 3, 5)]
        [InlineData(2, 5, 0)]
        [InlineData(3, 2, 1)]
        [InlineData(4, 1, 4)]
        [InlineData(5, 0, 2)]
        [InlineData(6, 4, 3)]
        public void Slots_5_and_6_per_state(int state, int slot5, int slot6)
        {
            Assert.Equal(slot5, FixBannedGoodsRules.Fixed(5, state));
            Assert.Equal(slot6, FixBannedGoodsRules.Fixed(6, state));
        }

        [Fact]
        public void The_game_slots_stay_with_the_game()
        {
            for (int state = 1; state <= 6; state++)
            {
                for (int slot = 0; slot < FixBannedGoodsRules.GameSlots; slot++) { Assert.Equal(-1, FixBannedGoodsRules.Fixed(slot, state)); }
            }
            // The game's table, state 1: To Al Ph Co Me.
            Assert.Equal(new[] { 4, 0, 1, 2, 5 }, Row(1, 5));
        }

        [Theory]
        [InlineData(-1, 1)]
        [InlineData(7, 1)]
        [InlineData(5, 0)]
        [InlineData(5, 7)]
        public void Outside_the_table_is_minus_one(int slot, int state)
        {
            Assert.Equal(-1, FixBannedGoodsRules.Fixed(slot, state));
        }
    }
}
