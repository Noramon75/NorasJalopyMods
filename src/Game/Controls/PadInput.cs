using UnityEngine;

namespace NorasJalopyMods
{
    // The gamepad reads of the pad fixes (Fix: D-pad left with a gamepad, Fix: Error on a gamepad
    // click with empty hands) go through here instead of straight to UnityEngine.Input. In the
    // release build this is the plain read. In builds with the debug console the console can stand
    // in for a pad: "pad dpad left|right" holds the D-pad axis for a moment, "pad click" makes the
    // next read of the pad's click button true once, so those paths run without a pad connected.
    // The game's input manager maps JoypadDpadX to a pad axis and Fire1 to joystick button 0 only,
    // so neither the mouse nor the keyboard reaches them.
    public static class PadInput
    {
        // Replaces Input.GetAxis(name) at the patched sites.
        public static float Axis(string name)
        {
#if DEV_CONSOLE
            if (name == axisName && Time.realtimeSinceStartup < axisUntil) { return axisValue; }
#endif
            return Input.GetAxis(name);
        }

        // Replaces Input.GetButtonDown(name) at the patched sites.
        public static bool ButtonDown(string name)
        {
#if DEV_CONSOLE
            if (name == buttonName && Time.realtimeSinceStartup < buttonUntil) { buttonName = null; return true; }
#endif
            return Input.GetButtonDown(name);
        }

#if DEV_CONSOLE
        static string axisName;
        static float axisValue;
        static float axisUntil;
        static string buttonName;
        static float buttonUntil;

        // The axis reads value for the given time (the D-pad code acts once and then waits 0.3 s).
        internal static void HoldAxis(string name, float value, float seconds)
        {
            axisName = name;
            axisValue = value;
            axisUntil = Time.realtimeSinceStartup + seconds;
        }

        // The next read of the button within the given time is a press.
        internal static void Press(string name, float seconds)
        {
            buttonName = name;
            buttonUntil = Time.realtimeSinceStartup + seconds;
        }
#endif
    }
}
