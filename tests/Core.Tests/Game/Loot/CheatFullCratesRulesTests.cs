using System.Collections.Generic;

namespace NorasJalopyMods.Core.Tests
{
    public class CheatFullCratesRulesTests
    {
        // The extra rolls come from the queue; the test checks how many were drawn.
        static int Full(int roll, int slots, int[] extra, out int drawn)
        {
            var rolls = new Queue<int>(extra);
            int count = 0;
            int result = CheatFullCratesRules.Full(roll, slots, () => { count++; return rolls.Dequeue(); });
            drawn = count;
            return result;
        }

        [Theory]
        // roll 0: the first extra roll (<= 75 adds one), then the second while still below the slots.
        [InlineData(0, 6, new[] { 10, 99 }, 2)]
        [InlineData(0, 6, new[] { 80, 99 }, 2)]
        // roll 0 with one slot: the first extra roll fills it, so the second is not drawn.
        [InlineData(0, 1, new[] { 10 }, 1)]
        [InlineData(0, 1, new[] { 80, 5 }, 2)]
        // a roll above 0 below the slots: only the second extra roll.
        [InlineData(3, 6, new[] { 40 }, 1)]
        public void A_crate_is_full_and_the_game_s_extra_rolls_are_drawn_as_without_the_cheat(int roll, int slots, int[] extra, int expectedDrawn)
        {
            int drawn;
            Assert.Equal(slots, Full(roll, slots, extra, out drawn));
            Assert.Equal(expectedDrawn, drawn);
        }

        [Fact]
        public void A_crate_without_slots_keeps_the_game_s_count()
        {
            int drawn;
            Assert.Equal(0, Full(0, 0, new int[0], out drawn));
            Assert.Equal(0, drawn);
        }
    }
}
