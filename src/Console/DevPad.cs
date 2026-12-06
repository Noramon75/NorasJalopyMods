using System.Globalization;
using UnityEngine;

namespace NorasJalopyMods
{
    // Debug console: a stand-in for a gamepad at the reads that go through PadInput (the pad fixes'
    // sites in DragRigidbody.Update). "pad dpad left|right" holds the D-pad axis for 0.1 s (the game
    // acts once and then waits 0.3 s); "pad click" makes the next read of the pad's click button
    // (Fire1) within 2 s a press; "pad mode [n]" shows or sets mainMenu.padInput of the player's
    // camera (0 keyboard and mouse, 1 gamepad; the game reads it from its options), which the pad
    // click branch tests. Other pad reads of the game are not reached.
    internal static class DevPad
    {
        internal static string Run(string[] a)
        {
            string what = a.Length > 1 ? a[1].ToLowerInvariant() : "";
            if (what == "dpad" && a.Length > 2 && (a[2].ToLowerInvariant() == "left" || a[2].ToLowerInvariant() == "right"))
            {
                float value = a[2].ToLowerInvariant() == "left" ? -1f : 1f;
                PadInput.HoldAxis("JoypadDpadX", value, 0.1f);
                return "D-pad " + a[2].ToLowerInvariant() + " for 0.1 s (JoypadDpadX " + value.ToString("0", CultureInfo.InvariantCulture) + ")";
            }
            if (what == "click")
            {
                PadInput.Press("Fire1", 2f);
                return "pad click: the next read of Fire1 within 2 s is a press";
            }
            if (what == "mode")
            {
                Camera cam = Camera.main;
                mainMenu menu = cam == null ? null : cam.GetComponent(typeof(mainMenu)) as mainMenu;
                if (menu == null) { return "no mainMenu on the camera"; }
                if (a.Length > 2)
                {
                    int n;
                    if (!int.TryParse(a[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) { return DevHelp.Usage("pad"); }
                    menu.padInput = n;
                }
                return "mainMenu.padInput " + menu.padInput;
            }
            return DevHelp.Usage("pad");
        }
    }
}
