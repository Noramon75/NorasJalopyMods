namespace NorasJalopyMods.Core.Tests
{
    // Dialogs hidden: the hint for the border guard's hidden fine lines (QolNoDialogsRules).
    public class QolNoDialogsRulesTests
    {
        [Fact]
        public void Goods_are_named_by_kind_with_their_counts()
        {
            Assert.Equal("Fine to pay: 50 (4 banned, 1 stolen)", QolNoDialogsRules.FineHint(50, false, 4, 1, 0, false));
        }

        [Fact]
        public void Only_the_kinds_found_are_named()
        {
            Assert.Equal("Fine to pay: 20 (2 banned)", QolNoDialogsRules.FineHint(20, false, 2, 0, 0, false));
            Assert.Equal("Fine to pay: 10 (1 stolen)", QolNoDialogsRules.FineHint(10, false, 0, 1, 0, false));
        }

        [Fact]
        public void Driving_offences_are_named_after_the_goods()
        {
            Assert.Equal("Fine to pay: 30 (3 driving offences)", QolNoDialogsRules.FineHint(30, false, 0, 0, 3, false));
            Assert.Equal("Fine to pay: 10 (1 driving offence)", QolNoDialogsRules.FineHint(10, false, 0, 0, 1, false));
            Assert.Equal("Fine to pay: 45 (1 banned, 2 driving offences)", QolNoDialogsRules.FineHint(45, false, 1, 0, 2, false));
        }

        [Theory]
        [InlineData(30, 20, 50, true)]
        [InlineData(30, 20, 49, false)]  // the wallet covers only the goods: two payments, as in the game
        [InlineData(30, 0, 100, false)]  // no driving fine owed
        [InlineData(0, 20, 100, false)]  // no goods: the driving fine is the only fine anyway
        [InlineData(30, 20, int.MaxValue, true)]  // Hard mode: every fine is paid in full
        public void Paid_together_only_when_the_funds_cover_both(int goods, int fare, int funds, bool together)
        {
            Assert.Equal(together, QolNoDialogsRules.Together(goods, fare, funds));
        }

        [Fact]
        public void The_amount_has_cents_with_Money_with_cents()
        {
            Assert.Equal("Fine to pay: 120.00 (6 banned)", QolNoDialogsRules.FineHint(120, true, 6, 0, 0, false));
        }

        [Fact]
        public void Short_of_money_says_so()
        {
            Assert.Equal("Not enough money for the fine: 40 (4 banned)", QolNoDialogsRules.FineHint(40, false, 4, 0, 0, true));
        }

        [Fact]
        public void Without_reasons_only_the_amount()
        {
            Assert.Equal("Fine to pay: 0", QolNoDialogsRules.FineHint(0, false, 0, 0, 0, false));
        }

        [Theory]
        [InlineData(0, 10, 0)]
        [InlineData(10, 10, 1)]
        [InlineData(30, 10, 3)]
        [InlineData(45, 15, 3)]
        [InlineData(25, 10, 3)]
        [InlineData(20, 0, 0)]
        public void Offences_from_the_penalty_fare(int fare, int rate, int offences)
        {
            Assert.Equal(offences, QolNoDialogsRules.Offences(fare, rate));
        }
    }
}
