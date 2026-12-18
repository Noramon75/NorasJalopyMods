using System.Collections;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Fix: Uncle stuck after a crash (key UncleCrashFix). CarControleScript.OnCollisionEnter starts
    // UncleLogic.CarCollisionLight, CarCollisionMed, or CarCollisionHeavy by name on every contact
    // of the car (speed bands 10 to 30, 30 to 60, 100 and up), whether the uncle talks or not. Each
    // clears his speech stack and runs a speech of its own (InterruptCheck, InterruptSpeech) that
    // ends with a click. Nothing serialises his speeches: a second collision line, or a route line
    // (DialogueCheck tests only dialogueConvoItem, not interruptConvoItem), starts a second speech
    // on the same label and the shared speechStack, textFinished, and inputRestrict, which garbles
    // the text and can leave the state of the speech inconsistent. The state is in memory only and
    // a sleep does not reset it (BedLogic.UncleReadyForNextDay only seats him), so a stuck uncle
    // stays silent (docs/game/uncle.md). With the fix:
    //  - Collision: a collision starts his reaction only while he is quiet and no collision line
    //    is pending, and not within a second of the last reaction (FixUncleCrashRules);
    //  - Route: a route line that would start while a collision line runs goes to the front of his
    //    queue instead (the game resumes the queue after the collision line);
    //  - Reset: at wake-up his speech state is cleared.
    public static class FixUncleCrash
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.UncleCrashFix);
        static float lastReaction = -1000f;

        // Replaces "uncle.StartCoroutine(name)" for the three collision lines in
        // CarControleScript.OnCollisionEnter; null when the reaction is dropped (the game pops it).
        public static Coroutine Collision(MonoBehaviour uncle, string line)
        {
            UncleLogic logic = on.On ? uncle as UncleLogic : null;
            if (logic == null) { return uncle.StartCoroutine(line); }
            bool pending = !string.IsNullOrEmpty(logic.interruptConvoItem) || !string.IsNullOrEmpty(logic.interruptChecker);
            if (!FixUncleCrashRules.Reacts(logic.isTalking, pending, Time.time, lastReaction)) { return null; }
            lastReaction = Time.time;
            return uncle.StartCoroutine(line);
        }

        // Prefix of UncleLogic.DialogueCheck (a coroutine starter): null runs the original, an empty
        // enumerator refuses. While a collision line runs (interruptConvoItem set) the route line
        // is queued at the front, which is where the game puts a line it cannot say, and the
        // caller sees canSpeak false and ends; ResumeTalkingFromList starts it after the collision
        // line.
        public static IEnumerator Route(UncleLogic uncle)
        {
            if (!on.On || uncle == null || string.IsNullOrEmpty(uncle.interruptConvoItem)) { return null; }
            uncle.canSpeak = false;
            string line = uncle.dialogueChecker;
            if (!string.IsNullOrEmpty(line) && !uncle.textQueue.Contains(line)) { uncle.textQueue.Insert(0, line); }
            uncle.dialogueChecker = string.Empty;
            Log(Level.Debug, "uncle crash: route line '" + line + "' waits for the collision line");
            return new object[0].GetEnumerator();
        }

        // Prefix of BedLogic.UncleReadyForNextDay (the morning after a sleep): his speech state is
        // cleared before the game seats him and starts the day's first speech.
        public static void Reset(BedLogic bed)
        {
            if (!on.On) { return; }
            UncleLogic uncle = Scene.Uncle();
            if (uncle == null) { return; }
            uncle.StopCoroutine("InterruptCheck");
            uncle.StopCoroutine("InterruptSpeech");
            uncle.StopCoroutine("DialogueCheck");
            uncle.StopCoroutine("DialogueSpeech");
            uncle.StopCoroutine("ResumeTalkingFromList");
            uncle.StopCoroutine("ClearDialogue");
            uncle.isTalking = false;
            uncle.canSpeak = true;
            uncle.textFinished = false;
            uncle.dialogueConvoItem = string.Empty;
            uncle.interruptConvoItem = string.Empty;
            uncle.interruptChecker = string.Empty;
            uncle.dialogueChecker = string.Empty;
            if (uncle.textQueue != null) { uncle.textQueue.Clear(); }
            if (uncle.speechStack != null) { uncle.speechStack.Clear(); }
            DragRigidbody hands = PlayerHands.Get();
            if (hands != null) { hands.inputRestrict = false; }
            if (uncle.dialogueHolder != null)
            {
                DialogueStuffs text = uncle.dialogueHolder.GetComponent(typeof(DialogueStuffs)) as DialogueStuffs;
                if (text != null) { text.StopTypeText(); }
            }
            uncle.ClearDialogueInstant();
            if (uncle.director != null)
            {
                Director director = uncle.director.GetComponent(typeof(Director)) as Director;
                if (director != null) { director.BubbleOff(); }
            }
            lastReaction = -1000f;
            Log(Level.Debug, "uncle crash: speech state of the uncle cleared at wake-up");
        }
    }
}
