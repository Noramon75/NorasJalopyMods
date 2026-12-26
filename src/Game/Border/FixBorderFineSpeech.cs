using UnityEngine;

namespace NorasJalopyMods
{
    // Fix: Fine paid during the guard's speech (key BorderFineSpeechFix). The speeches for a
    // driving fine, stolen goods, and banned goods set BorderLogic.readyToTakeWallet and enable the
    // window's collider when they start, and each line waits for a click, so the wallet can be handed
    // over while the guard still speaks. BorderLogic.FinePaid then starts the NoSearch coroutine,
    // whose DialogueCheck sees the running speech (dialogueConvoItem is set until it ends), queues
    // itself behind it, and ends without OpenGate: the flags are cleared and the window is off, so
    // neither the passport nor the wallet is accepted again (docs/game/border.md). With the fix the
    // click is ignored while the guard speaks; nothing is taken, no note is shown, and the payment
    // works once the speech is over.
    public static class FixBorderFineSpeech
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.BorderFineSpeechFix);

        // Prefix of BorderLogic.ActionRelay: true skips the method.
        public static bool Refuse(BorderLogic border)
        {
            if (!on.On || border == null || !border.readyToTakeWallet || !border.isTalking) { return false; }
            Camera camera = Camera.main;
            var drag = camera == null ? null : camera.GetComponent(typeof(DragRigidbody)) as DragRigidbody;
            bool holdsWallet = drag != null && drag.isHolding1 != null && drag.isHolding1.name == "Wallet";
            return FixBorderFineSpeechRules.Refuses(border.readyToTakeWallet, border.isTalking, holdsWallet);
        }
    }
}
