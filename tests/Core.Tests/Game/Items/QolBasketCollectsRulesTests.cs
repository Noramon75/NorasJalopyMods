namespace NorasJalopyMods.Core.Tests
{
    public class QolBasketCollectsRulesTests
    {
        [Theory]
        [InlineData(1, 1, 1, "Small")]
        [InlineData(1, 2, 1, "Tall")]
        [InlineData(2, 2, 1, "Slots")]
        [InlineData(2, 1, 2, "Slots")]
        [InlineData(4, 2, 3, "Slots")]
        [InlineData(4, 1, 1, "Slots")]
        [InlineData(1, 1, 2, "None")]
        [InlineData(5, 2, 2, "None")]
        public void Shape_follows_the_sizes_of_InstantTrigger(int x, int y, int z, string expected)
        {
            Assert.Equal(expected, QolBasketCollectsRules.ShapeOf(x, y, z).ToString());
        }

        [Theory]
        [InlineData("CarKey", 0, true)]
        [InlineData("PassportStuff", 0, true)]
        [InlineData("Wallet", 0, true)]
        [InlineData("Wallet", 3, false)]
        [InlineData("Beer", 0, false)]
        public void Key_passport_and_wallet_are_personal(string name, int id, bool expected)
        {
            Assert.Equal(expected, QolBasketCollectsRules.IsPersonal(name, id));
        }

        // The game's pick-up puts the item into the first free hand; the arrangement for the
        // placement puts it first, and after the placement (MoveItemsRightInventory) the other
        // hands are back in their old order, moved up over a free hand 1.
        [Theory]
        [InlineData("basket", null, null, "basket", null, null)]
        [InlineData("basket", "x", null, "basket", "x", null)]
        [InlineData("x", "basket", null, "x", "basket", null)]
        [InlineData("basket", null, "y", "basket", "y", null)]
        [InlineData(null, "basket", null, "basket", null, null)]
        [InlineData(null, "basket", "y", "basket", "y", null)]
        public void After_the_placement_the_other_hands_are_as_before(string h1, string h2, string h3, string a1, string a2, string a3)
        {
            var picked = new[] { h1, h2, h3 };
            int free = QolBasketCollectsRules.FreeHand(picked);
            picked[free] = "item";
            var arranged = QolBasketCollectsRules.Arrange(picked, free);
            Assert.Equal("item", arranged[0]);
            Assert.Equal(new[] { a1, a2, a3 }, QolBasketCollectsRules.AfterPlacement(arranged));
        }

        [Fact]
        public void No_free_hand_with_three_items()
        {
            Assert.Equal(-1, QolBasketCollectsRules.FreeHand(new[] { "a", "b", "c" }));
            Assert.Equal(1, QolBasketCollectsRules.FreeHand(new[] { "a", null, "c" }));
        }
    }
}
