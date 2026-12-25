using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Fix: Mouse comes loose after switching windows (key FreeMouseFix), docs/game/controls.md. Windows
    // releases the mouse when the game's window loses the focus. mainMenu.Update holds it again at the
    // next key only while mainMenu.lockCursor is set, and MagazineLogic leaves that off when the Laika
    // catalogue is closed; besides, setting Screen.lockCursor to the value it already has does
    // nothing. With the fix the mouse is held again on return if it was held before.
    public static class FixFreeMouse
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.FreeMouseFix);

        internal static bool On { get { return on.On; } }

        internal static void Attach(RouteGenerator rg)
        {
            if (rg == null || rg.GetComponent(typeof(FreeMouseWatch)) != null) { return; }
            rg.gameObject.AddComponent(typeof(FreeMouseWatch));
        }
    }

    public class FreeMouseWatch : MonoBehaviour
    {
        // Frames after the return in which the mouse is taken again: Windows may still be switching.
        const int Tries = 5;

        // Whether the mouse was held in the last frames with the focus, newest first. The engine may
        // clear Screen.lockCursor a frame before it reports the loss.
        bool held, heldBefore;
        bool wanted;
        bool focus = true;
        int tries;

        void OnApplicationFocus(bool has)
        {
            if (!has && focus) { wanted = held || heldBefore; }
            if (has && !focus && wanted) { tries = Tries; }
            focus = has;
        }

        void Update()
        {
            if (!focus) { return; }
            if (tries > 0)
            {
                tries--;
                mainMenu menu = FixFreeMouse.On && Camera.main != null ? Camera.main.GetComponent(typeof(mainMenu)) as mainMenu : null;
                if (menu != null && menu.isPaused == 0)
                {
                    Screen.lockCursor = false;
                    Screen.lockCursor = true;
                    if (tries == 0) { Log(Level.Debug, "mouse held again after the return to the game"); }
                }
                else { tries = 0; }
            }
            heldBefore = held;
            held = Screen.lockCursor;
        }
    }
}
