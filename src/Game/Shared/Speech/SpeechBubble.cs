using System;
using UnityEngine;

namespace NorasJalopyMods
{
    // A speech bubble of the mods' own speakers (the Laika fan, Hard mode's newspaper): the game's
    // shared bubble and typewriter (Director.BubbleOn, DialogueStuffs.StartTypeText), as every
    // speaker uses them; cleared as Scene1_Logic.ClearDialogue clears the uncle's lines. The
    // speaker object needs the two messages the typewriter sends: TextFinished (the line is typed)
    // and StopInputRestrictStopper (sent when it starts).
    internal static class SpeechBubble
    {

        static DragRigidbody Hands()
        {
            Camera cam = Camera.main;
            return cam != null ? cam.GetComponent(typeof(DragRigidbody)) as DragRigidbody : null;
        }

        internal static bool InputRestricted()
        {
            DragRigidbody hands = Hands();
            return hands != null && hands.inputRestrict;
        }

        internal static void RestrictInput()
        {
            DragRigidbody hands = Hands();
            if (hands != null) { hands.inputRestrict = true; }
        }

        internal static void ReleaseInput()
        {
            DragRigidbody hands = Hands();
            if (hands != null) { hands.inputRestrict = false; }
        }

        static DialogueStuffs Stuffs(Component at, out Director director)
        {
            director = at.GetComponent(typeof(Director)) as Director;
            return director != null && director.dialogueHolder != null ? director.dialogueHolder.GetComponent(typeof(DialogueStuffs)) as DialogueStuffs : null;
        }

        // at: a component on the Director's object; name: the bubble's name line.
        internal static bool Say(Component at, Transform mouth, string line, GameObject speaker, string name)
        {
            Director director;
            DialogueStuffs stuffs = Stuffs(at, out director);
            if (stuffs == null) { return false; }
            // Any name key; the name is set right after (TypeText writes it when it starts).
            director.BubbleOn(mouth, "ui_name_06");
            // A shown line, as each game speaker's BubbleOn reports its kind to Dialogs hidden: without
            // it a line hidden just before (a switched-off receptionist or uncle) would keep this one
            // invisible too, typed at once and continued by itself.
            QolNoDialogs.Bubble(0);
            stuffs._name = name;
            stuffs.word = line;
            stuffs.StartTypeText(speaker);
            return true;
        }

        // The next line in the open bubble (the name stays), as the game's speakers go from line to line.
        internal static void Next(Component at, string line, GameObject speaker)
        {
            Director director;
            DialogueStuffs stuffs = Stuffs(at, out director);
            if (stuffs == null) { return; }
            stuffs.LeftClickAnimStop();
            UILabel label = director.dialogueHolder.GetComponent(typeof(UILabel)) as UILabel;
            if (label != null) { label.text = string.Empty; }
            stuffs.word = line;
            stuffs.StartTypeText(speaker);
        }

        // The game's click icon below a typed line (as every speaker shows it before waiting).
        internal static void ClickIcon(Component at)
        {
            Director director;
            DialogueStuffs stuffs = Stuffs(at, out director);
            if (stuffs != null) { stuffs.LeftClickAnim(); }
        }

        // The click that ends a typed line, polled as the game's speakers poll it (Fire1 or the two
        // dialog keys of the key binding page, mainMenu.assignedInputStrings 16 and 17), through
        // Dialogs continue by themselves; not in the pause menu.
        internal static bool Clicked()
        {
            if (Time.timeScale < 1f) { return false; }
            bool clicked = Input.GetButtonDown("Fire1");
            Camera cam = Camera.main;
            mainMenu menu = cam != null ? cam.GetComponent(typeof(mainMenu)) as mainMenu : null;
            string[] keys = menu != null ? menu.assignedInputStrings : null;
            if (!clicked && keys != null && keys.Length > 17)
            {
                clicked = Key(keys[16]) || Key(keys[17]);
            }
            return QolAutoDialogs.Click(clicked);
        }

        static bool Key(string name)
        {
            if (string.IsNullOrEmpty(name)) { return false; }
            try { return Input.GetKeyDown(name); }
            catch (ArgumentException) { return false; }
        }

        internal static void Clear(Component at)
        {
            Director director;
            DialogueStuffs stuffs = Stuffs(at, out director);
            if (stuffs == null) { return; }
            UILabel label = director.dialogueHolder.GetComponent(typeof(UILabel)) as UILabel;
            if (label != null) { label.text = string.Empty; }
            UILabel name = stuffs._nameHolder != null ? stuffs._nameHolder.GetComponent(typeof(UILabel)) as UILabel : null;
            if (name != null) { name.text = string.Empty; }
            stuffs.LeftClickAnimStop();
            director.BubbleOff();
            stuffs.StopTypeText();
            stuffs.word = string.Empty;
        }
    }
}
