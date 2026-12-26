using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Dialogs continue by themselves (key AutoDialogs): a finished dialog line continues by itself after Wait seconds,
    // as if the player had clicked (docs/game/dialogs.md). Every speaker (the uncle, the tutorial,
    // the motel, its guests, the border guard, the shops, the Laika dealer) shows its line and, once
    // it is typed, the left-click icon (DialogueStuffs.LeftClickAnim) and polls
    // Input.GetButtonDown("Fire1") until the player clicks; the patch passes each of those polls
    // through Click. The wait runs in game time, so a paused game does not advance a line.
    public static class QolAutoDialogs
    {
        public const float Wait = 5f;

        static readonly ModSwitch on = new ModSwitch(ModKeys.AutoDialogs);

        // Set by the debug console (dialogs <seconds>) so game tests do not wait 5 s per line;
        // below 0 the mod's own wait applies.
        internal static float TestWait = -1f;

        static DialogueStuffs stuffs;
        static float since = -1f;

        // A dialog's click poll: the player's click, or true once the click icon has shown for the wait.
        public static bool Click(bool clicked)
        {
            if (clicked) { since = -1f; return true; }
            // A line hidden by Dialogs hidden continues on its own, whatever this mod's switch.
            bool hidden = QolNoDialogs.Hidden;
            if (!(on.On || TestWait >= 0f || hidden) || !ClickIconShown()) { since = -1f; return false; }
            if (since < 0f) { since = Time.time; }
            float wait = hidden ? QolNoDialogs.HiddenWait : TestWait >= 0f ? TestWait : Wait;
            if (Time.time - since < wait) { return false; }
            since = -1f;
            Log(Level.Debug, "Dialogs continue by themselves: line continued");
            return true;
        }

        // The left-click icon below the line: LeftClickIcon and LeftClickIcon2 alternate sprites 0 and 1
        // of DialogueStuffs.sprites on its spriteHolder; LeftClickAnimStop clears it. Also the debug
        // console's "await line".
        internal static bool ClickIconShown()
        {
            if (stuffs == null)
            {
                GameObject director = GameObject.FindWithTag("Director");
                Director d = director == null ? null : director.GetComponent(typeof(Director)) as Director;
                stuffs = d == null || d.dialogueHolder == null ? null : d.dialogueHolder.GetComponent(typeof(DialogueStuffs)) as DialogueStuffs;
                if (stuffs == null) { return false; }
            }
            if (stuffs.spriteHolder == null || stuffs.sprites == null || stuffs.sprites.Length < 2) { return false; }
            var icon = stuffs.spriteHolder.GetComponent(typeof(SpriteRenderer)) as SpriteRenderer;
            if (icon == null || icon.sprite == null) { return false; }
            return icon.sprite == stuffs.sprites[0] || icon.sprite == stuffs.sprites[1];
        }
    }
}
