using System.Collections.Generic;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Cockpit settings are saved: the car's windows and flaps keep their state in the save.
    // The game saves neither: after loading both windows are up (WindowLogic.isOpen false) and
    // every flap (MirrorLogic: the wing mirror, the rear-view mirror, both sun visors) is in its
    // first position. The mod writes them into one key of the save at every save and sets them back
    // when the car's objects start, without the game's animation and sound.
    public static class QolKeepCockpit
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.KeepCockpit);
        // WindowLogic.Trigger turns the window handle with iTween.RotateBy "z" -4.6 (in turns) when
        // the window opens and +4.6 when it closes; the window moves to windowDownLoc / windowUpLoc.
        const float HandleTurnDegrees = -4.6f * 360f;

        // End of mainMenu.SaveData (every save: bed, leaving to the title, the border). With the
        // mod off the key stays as it was.
        public static void Saved(mainMenu menu)
        {
            if (!on.On) { return; }
            try
            {
                List<KeyValuePair<string, bool>> states = Current();
                if (states == null) { return; }
                string value = QolKeepCockpitRules.Format(states);
                ES2.Save(value, QolKeepCockpitRules.SaveKey);
                Log(Level.Debug, "Cockpit settings are saved: saved " + value);
            }
            catch (System.Exception e) { Log(Level.Error, "Cockpit settings are saved: saving failed: " + e.Message); }
        }

        // End of MainMenuClickers.EraseSaveData (both ways to start a new game). Also with the mod
        // off, so a later switch-on never carries the old game's states into the new one.
        public static void Erase(MainMenuClickers menu)
        {
            try { if (ES2.Exists(QolKeepCockpitRules.SaveKey)) { ES2.Delete(QolKeepCockpitRules.SaveKey); } }
            catch (System.Exception e) { Log(Level.Error, "Cockpit settings are saved: deleting the key failed: " + e.Message); }
        }

        // End of WindowLogic.Start; acts on the two windows of the player's car.
        public static void Window(WindowLogic w)
        {
            if (!on.On || w.isOpen || w.window == null) { return; }
            CarLogic car = Scene.LogicOf(Scene.CarObject());
            if (car == null) { return; }
            string name = w.gameObject == car.leftWindowHandle ? QolKeepCockpitRules.DriverWindow
                : w.gameObject == car.rightWindowHandle ? QolKeepCockpitRules.PassengerWindow : null;
            bool open;
            if (name == null || !Saved().TryGetValue(name, out open) || !open) { return; }
            // The state WindowLogic.Trigger leaves after opening. The in-car sound needs nothing:
            // the game checks the windows when the door closes behind the player (DoorLogic.DoorClosed).
            w.isOpen = true;
            w.window.transform.localPosition = w.windowDownLoc;
            Transform handle = w.transform.parent;
            if (handle != null) { handle.localEulerAngles += new Vector3(0f, 0f, HandleTurnDegrees); }
            Log(Level.Info, "Cockpit settings are saved: " + name + " open");
        }

        // End of MirrorLogic.Start; acts on the flaps of the player's car.
        public static void Mirror(MirrorLogic m)
        {
            if (!on.On || m.positionRotation == null || m.positionRotation.Length < 2) { return; }
            Transform t = m.transform.parent;
            GameObject car = Scene.CarObject();
            if (t == null || car == null || !m.transform.IsChildOf(car.transform.root)) { return; }
            bool second;
            if (!Saved().TryGetValue(QolKeepCockpitRules.MirrorPrefix + t.name, out second)) { return; }
            int pos = second ? 1 : 0;
            if (m.currentPos == pos) { return; }
            t.localRotation = Quaternion.Euler(m.positionRotation[pos]);
            m.currentPos = pos;
            Log(Level.Info, "Cockpit settings are saved: " + t.name + " in position " + (pos + 1));
        }

        // The key is read for every object that starts; six objects per load.
        static Dictionary<string, bool> Saved()
        {
            try
            {
                return ES2.Exists(QolKeepCockpitRules.SaveKey)
                    ? QolKeepCockpitRules.Parse(ES2.Load<string>(QolKeepCockpitRules.SaveKey))
                    : new Dictionary<string, bool>();
            }
            catch (System.Exception e)
            {
                Log(Level.Error, "Cockpit settings are saved: loading failed: " + e.Message);
                return new Dictionary<string, bool>();
            }
        }

        // The states as they are now (null without the car); also for the debug console's "car cockpit".
        internal static List<KeyValuePair<string, bool>> Current()
        {
            CarLogic car = Scene.LogicOf(Scene.CarObject());
            if (car == null) { return null; }
            var states = new List<KeyValuePair<string, bool>>();
            WindowLogic w = Window(car, false);
            if (w != null) { states.Add(new KeyValuePair<string, bool>(QolKeepCockpitRules.DriverWindow, w.isOpen)); }
            w = Window(car, true);
            if (w != null) { states.Add(new KeyValuePair<string, bool>(QolKeepCockpitRules.PassengerWindow, w.isOpen)); }
            foreach (MirrorLogic m in Flaps(car))
            {
                states.Add(new KeyValuePair<string, bool>(QolKeepCockpitRules.MirrorPrefix + m.transform.parent.name, m.currentPos == 1));
            }
            return states;
        }

        // The saved value, or null when the save has none.
        internal static string SavedValue()
        {
            return ES2.Exists(QolKeepCockpitRules.SaveKey) ? ES2.Load<string>(QolKeepCockpitRules.SaveKey) : null;
        }

        internal static WindowLogic Window(CarLogic car, bool passenger)
        {
            GameObject handle = passenger ? car.rightWindowHandle : car.leftWindowHandle;
            return handle == null ? null : handle.GetComponent(typeof(WindowLogic)) as WindowLogic;
        }

        // Every MirrorLogic of the car (wing mirror, rear-view mirror, sun visors).
        internal static List<MirrorLogic> Flaps(CarLogic car)
        {
            var list = new List<MirrorLogic>();
            foreach (Component c in car.transform.root.GetComponentsInChildren(typeof(MirrorLogic), true))
            {
                MirrorLogic m = (MirrorLogic)c;
                if (m.transform.parent != null) { list.Add(m); }
            }
            return list;
        }
    }
}
