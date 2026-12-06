using System;
using System.Collections.Generic;
using System.Linq;

namespace NorasJalopyMods.Core.Tests
{
    public class SfxRadioMusicRulesTests
    {
        static readonly string[] Files = { "a.mp3", "b.mp3", "c.mp3", "d.mp3", "e.mp3" };

        [Fact]
        public void List_order_is_the_list()
        {
            Assert.Equal(Files, SfxRadioMusicRules.Order(Files, false, new Random(1)));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(7)]
        public void Shuffle_is_a_permutation(int seed)
        {
            var order = SfxRadioMusicRules.Order(Files, true, new Random(seed));
            Assert.Equal(Files.OrderBy(f => f), order.OrderBy(f => f));
        }

        [Fact]
        public void Shuffle_changes_the_order_for_some_seed()
        {
            Assert.Contains(Enumerable.Range(0, 20), seed => !SfxRadioMusicRules.Order(Files, true, new Random(seed)).SequenceEqual(Files));
        }

        [Fact]
        public void A_new_shuffled_round_does_not_start_with_the_file_just_played()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                var order = SfxRadioMusicRules.Order(Files, true, new Random(seed), "C.MP3");
                Assert.NotEqual("c.mp3", order[0]);
                Assert.Equal(Files.OrderBy(f => f), order.OrderBy(f => f));
            }
            // One file only: nothing else can come first.
            Assert.Equal("a.mp3", SfxRadioMusicRules.Order(new[] { "a.mp3" }, true, new Random(1), "a.mp3")[0]);
        }

        [Fact]
        public void Empty_input_gives_an_empty_order()
        {
            Assert.Empty(SfxRadioMusicRules.Order(new string[0], true, new Random(1)));
        }

        [Fact]
        public void Resume_goes_to_the_entry_after_the_saved_path_ignoring_case()
        {
            Assert.Equal(2, SfxRadioMusicRules.Resume(Files, "B.MP3"));
        }

        [Fact]
        public void Resume_wraps_at_the_end()
        {
            Assert.Equal(0, SfxRadioMusicRules.Resume(Files, "e.mp3"));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("x.mp3")]
        public void Resume_starts_at_the_beginning_without_a_match(string saved)
        {
            Assert.Equal(0, SfxRadioMusicRules.Resume(Files, saved));
        }

        [Fact]
        public void Resume_of_an_empty_order_is_zero()
        {
            Assert.Equal(0, SfxRadioMusicRules.Resume(new List<string>(), "a.mp3"));
        }
    }
}
