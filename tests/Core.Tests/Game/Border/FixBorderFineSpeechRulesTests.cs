namespace NorasJalopyMods.Core.Tests
{
    // Fix: Fine paid during the guard's speech (FixBorderFineSpeechRules).
    public class FixBorderFineSpeechRulesTests
    {
        [Theory]
        // readyToTakeWallet, isTalking, wallet in hand 1, refused
        [InlineData(true, true, true, true)]     // the wallet during the speech
        [InlineData(true, false, true, false)]   // after the speech the payment works
        [InlineData(true, true, false, false)]   // other items and empty hands are the game's business
        [InlineData(false, true, true, false)]   // no fine pending: nothing to refuse
        [InlineData(false, false, false, false)]
        public void Only_the_wallet_during_the_speech_is_refused(bool ready, bool talking, bool wallet, bool refused)
        {
            Assert.Equal(refused, FixBorderFineSpeechRules.Refuses(ready, talking, wallet));
        }
    }
}
