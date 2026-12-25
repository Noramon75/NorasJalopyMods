using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Fix: Uncle falls silent in Bulgaria and Turkey (key UncleSilentFix), docs/game/uncle.md. The second
    // route line of these two legs (UncleLogic.BULDialogueA1, TURKDialogueA1) asks twice for its turn
    // (DialogueCheck) in one of its three variants. The first check gives it the turn
    // (dialogueConvoItem); the second finds the turn taken, by the line itself, and refuses. The line
    // ends without a word and never gives the turn back, so every later line waits for ever, also
    // "let's check in" (CarStoppedAtMotel), after which he gets out at the motel.
    public static class FixUncleSilent
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.UncleSilentFix);

        // Replaces "uncle.StartCoroutine(name)" of the second check: the line has its turn already
        // (the game has just tested canSpeak), so nothing is asked again.
        public static Coroutine SecondCheck(MonoBehaviour uncle, string name)
        {
            UncleLogic logic = on.On ? uncle as UncleLogic : null;
            if (logic == null) { return uncle.StartCoroutine(name); }
            Log(Level.Debug, "uncle silent: '" + logic.dialogueChecker + "' keeps its turn");
            logic.dialogueChecker = string.Empty;
            return null;
        }
    }
}
