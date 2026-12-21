namespace NorasJalopyMods
{
    // Fix: Fine paid during the guard's speech (docs/game/border.md). Engine-free so the app-side
    // tests can check it.
    internal static class FixBorderFineSpeechRules
    {
        // Whether the click on the window is refused: the guard waits for the wallet
        // (readyToTakeWallet), the wallet is in hand 1, and the guard is still speaking
        // (BorderLogic.isTalking, set by DialogueCheck when a speech is queued and cleared by the
        // end of DialogueSpeech together with dialogueConvoItem). The fine, stolen-goods, and
        // banned-goods speeches set readyToTakeWallet when they start, long before their last line.
        public static bool Refuses(bool readyToTakeWallet, bool talking, bool holdsWallet)
        {
            return readyToTakeWallet && talking && holdsWallet;
        }
    }
}
