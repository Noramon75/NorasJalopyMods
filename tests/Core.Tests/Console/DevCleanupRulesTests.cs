namespace NorasJalopyMods.Core.Tests
{
    public class DevCleanupRulesTests
    {
        [Fact]
        public void An_item_whose_index_is_its_place_is_right()
        {
            Assert.Equal(0, DevCleanupRules.Wrong(new[] { 0, 1, 2 }));
            Assert.Equal(0, DevCleanupRules.Wrong(new int[0]));
        }

        [Fact]
        public void Items_with_another_index_are_counted_and_destroyed_entries_are_not()
        {
            Assert.Equal(2, DevCleanupRules.Wrong(new[] { 1, 2 }));
            Assert.Equal(1, DevCleanupRules.Wrong(new[] { 0, DevCleanupRules.NoItem, 5 }));
        }

        [Fact]
        public void The_text_lists_every_entry_with_its_index()
        {
            Assert.Equal("cleanup list: 2 entries, 2 with a wrong index\n[0] Basket index 1 (wrong)\n[1] RepairKit index 2 (wrong)",
                DevCleanupRules.Describe(new[] { "Basket", "RepairKit" }, new[] { 1, 2 }));
            Assert.Equal("cleanup list: 1 entry, 0 with a wrong index\n[0] Basket index 0",
                DevCleanupRules.Describe(new[] { "Basket" }, new[] { 0 }));
            Assert.Equal("cleanup list: 0 entries, 0 with a wrong index", DevCleanupRules.Describe(new string[0], new int[0]));
        }
    }
}
