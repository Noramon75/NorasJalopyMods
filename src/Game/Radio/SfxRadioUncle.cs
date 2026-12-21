using System.Collections;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Uncle knows it all: five seconds into an own track (SfxRadioMusic) the uncle says its artist and
    // title (TrackTags), while the radio is on and the player sits in the car (docs/game/radio.md).
    //
    // During the story he speaks through his own interrupt lines, as when the radio is turned up
    // (UncleLogic.RadioTurnedLoud2): InterruptCheck under a name of its own decides whether he may
    // speak (not while restricted or at home, not twice over the same line) and puts a running story
    // conversation back at the start of his queue; InterruptSpeech then types the line with his voice
    // and animation, waits for the click (through Dialogs continue by themselves), and resumes the queue. After the story
    // the real uncle is gone and cannot speak; with Uncle rides along the same bubble is shown here,
    // in the same steps as InterruptSpeech, without his voice. The component sits on the radio's
    // object next to SfxRadioMusic, as StartTypeText sends its messages to the object it is given.
    internal sealed class SfxRadioUncle : MonoBehaviour
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.RadioUncle);
        const string InterruptName = "NorasJalopyMods.RadioTitle";

        RadioFreqLogic radio;
        RigidbodyController player;
        mainMenu menu;
        bool talking;
        bool textFinished;

        internal static bool On => on.On;

        void Start() { radio = GetComponent<RadioFreqLogic>(); }

        // From SfxRadioMusic once a track has played five seconds.
        internal void Say(string line)
        {
            if (!On || talking || string.IsNullOrEmpty(line)) { return; }
            string why = WhyNot();
            if (why != null) { Log(Level.Debug, "Uncle knows it all: silent (" + why + "): " + line); return; }
            UncleLogic uncle = Scene.Uncle();
            if (uncle == null) { return; }
            if (!uncle.uncleGoneForever) { StartCoroutine(StoryLine(uncle, line)); }
            else if (UncleRider.Riding) { StartCoroutine(RiderLine(uncle, line)); }
            else { Log(Level.Debug, "Uncle knows it all: silent (story over, uncle not riding along): " + line); }
        }

        // Radio on and the player in the car's seat (or driving); null when he may speak.
        string WhyNot()
        {
            CarLogic car = radio != null && radio.carLogic != null ? radio.carLogic.GetComponent<CarLogic>() : null;
            if (car == null) { return "no car"; }
            if (!car.radioOn) { return "radio off"; }
            Player.Controller(ref player);
            if (player == null || !(player.driving || Player.IsSat(player.seatObj))) { return "player not in the car"; }
            return null;
        }

        IEnumerator StoryLine(UncleLogic uncle, string line)
        {
            if (!uncle.isSat) { Log(Level.Debug, "Uncle knows it all: silent (uncle not in the car): " + line); yield break; }
            talking = true;
            uncle.interruptChecker = InterruptName;
            uncle.StartCoroutine("InterruptCheck");
            yield return new WaitForSeconds(0.2f);
            talking = false;
            if (!uncle.canSpeak || uncle.debugStopUncleWorking || uncle.uncleGoneForever) { Log(Level.Debug, "Uncle knows it all: the uncle cannot speak now: " + line); yield break; }
            uncle.speechStack.Clear();
            uncle.speechStack.Add(line);
            uncle.StartCoroutine("InterruptSpeech");
            Log(Level.Info, "Uncle knows it all: " + line);
        }

        IEnumerator RiderLine(UncleLogic uncle, string line)
        {
            Director director = uncle.director != null ? uncle.director.GetComponent<Director>() : null;
            DialogueStuffs stuffs = uncle.dialogueHolder != null ? uncle.dialogueHolder.GetComponent<DialogueStuffs>() : null;
            if (director == null || stuffs == null) { yield break; }
            // Someone else is speaking (a shopkeeper, the border guard): no title over them.
            if (director.dialogueBubble != null && director.dialogueBubble.activeSelf) { Log(Level.Debug, "Uncle knows it all: bubble in use: " + line); yield break; }
            talking = true;
            Log(Level.Info, "Uncle knows it all (riding along): " + line);
            director.BubbleOn(uncle.mouth, uncle.characterName);
            // The tail would point at the real uncle, far below the map after the story.
            if (director.dialogueBubbleTail != null) { director.dialogueBubbleTail.SetActive(false); }
            QolNoDialogs.Bubble(QolNoDialogs.Uncle);
            textFinished = false;
            stuffs.word = line;
            stuffs.StartTypeText(gameObject);
            while (!textFinished) { yield return null; }
            stuffs.LeftClickAnim();
            while (!QolAutoDialogs.Click(Clicked())) { yield return null; }
            stuffs.LeftClickAnimStop();
            UILabel text = uncle.dialogueHolder.GetComponent<UILabel>();
            if (text != null) { text.text = string.Empty; }
            UILabel name = stuffs._nameHolder != null ? stuffs._nameHolder.GetComponent<UILabel>() : null;
            if (name != null) { name.text = string.Empty; }
            director.BubbleOff();
            // As UncleLogic.StopInputRestrict: the player may use things again half a second later.
            yield return new WaitForSeconds(0.5f);
            DragRigidbody drag = stuffs._camera != null ? stuffs._camera.GetComponent<DragRigidbody>() : null;
            if (drag != null) { drag.inputRestrict = false; }
            talking = false;
        }

        // The click or one of the two dialog keys, as the uncle polls them.
        bool Clicked()
        {
            if (Input.GetButtonDown("Fire1")) { return true; }
            if (menu == null) { menu = Object.FindObjectOfType(typeof(mainMenu)) as mainMenu; }
            string[] keys = menu != null ? menu.assignedInputStrings : null;
            return keys != null && keys.Length > 17 && (Input.GetKeyDown(keys[16]) || Input.GetKeyDown(keys[17]));
        }

        // Messages of DialogueStuffs.StartTypeText and TypeText to the speaker's object.
        void TextFinished() { textFinished = true; }
        void StopInputRestrictStopper() { }

        void OnDestroy()
        {
            // A scene change during a riding-along line: the next scene builds its own bubble.
            talking = false;
        }
    }
}
