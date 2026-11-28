using UnityEngine;

namespace NorasJalopyMods
{
    // Extra buttons: keys for the dashboard controls in the driver's seat and a run key. The keys
    // come from keys.ini (KeyBindings) and each action acts only in its mode (KeyBindingsFormat:
    // on foot, in the car, driving mode off or on). The ignition needs the key inserted. The patch puts a prefix in each
    // control's Update() that calls Down(action) and then sends the control its click message
    // "Trigger"; the horn's and the ignition's "still held" / "released" checks are replaced by the
    // *Held / *Released methods, the ignition's "cursor on the key" check by IgnitionHovered; the
    // constant walking speed by WalkSpeed().
    public static class ExtraButtons
    {
        const float WalkingSpeed = 8f;   // RigidbodyController.FixedUpdate, game 1.0
        const float RunningSpeed = 16f;

        // The action names passed by the patched controls are the ids of KeyBindingsFormat.Actions.

        static bool? on;
        static RigidbodyController player;

        static bool On
        {
            get
            {
                if (on == null) { on = Settings.On(ModKeys.ExtraButtons); }
                return on.Value;
            }
        }

        // The player sits in the driver's seat (SeatLogic.isSat of the controller's seat) or drives
        // (RigidbodyController.driving, after a click on the steering wheel), and the game runs.
        internal static bool InDriverSeat()
        {
            if (player == null) { player = Object.FindObjectOfType(typeof(RigidbodyController)) as RigidbodyController; }
            if (player == null || Time.timeScale <= 0f) { return false; }
            if (player.driving) { return true; }
            if (player.seatObj == null) { return false; }
            SeatLogic seat = player.seatObj.GetComponent(typeof(SeatLogic)) as SeatLogic;
            return seat != null && seat.isSat;
        }

        // The action's mode is active now. Driving mode is RigidbodyController.driving (set by
        // CarLogic.DrivingGo, cleared by DrivingStop); on foot is every moment outside the driver's seat.
        static bool ModeActive(string action)
        {
            KeyAction a = KeyBindingsFormat.Find(action);
            if (a == null) { return false; }
            if (a.Mode == KeyMode.OnFoot) { return !InDriverSeat(); }
            if (!InDriverSeat()) { return false; }
            if (a.Mode == KeyMode.DrivingOn) { return player.driving; }
            if (a.Mode == KeyMode.DrivingOff) { return !player.driving; }
            return true;
        }

        static bool AnyKey(string action, bool down)
        {
            string[] slots = KeyBindings.Of(action);
            if (slots == null) { return false; }
            foreach (string key in slots)
            {
                if (key.Length > 0 && (down ? Input.GetKeyDown(key) : Input.GetKey(key))) { return true; }
            }
            return false;
        }

        public static bool Down(string action)
        {
            if (!On || !AnyKey(action, true) || !ModeActive(action)) { return false; }
            Messages.Show("ExtraButtons." + action, "Extra buttons: " + action);
            return true;
        }

        // The key test comes first: the mode check looks the player up and must not run every frame.
        static bool Held(string action) { return On && AnyKey(action, false) && ModeActive(action); }

        // A release counts in every mode, so a key held when the mode ends is not missed.
        static bool Released(string action)
        {
            if (!On) { return false; }
            string[] slots = KeyBindings.Of(action);
            if (slots == null) { return false; }
            foreach (string key in slots)
            {
                if (key.Length > 0 && Input.GetKeyUp(key)) { return true; }
            }
            return false;
        }

        public static bool IgnitionHeld(string original) { return Input.GetKey(original) || Held("Ignition"); }
        public static bool IgnitionReleased(string original) { return Input.GetKeyUp(original) || Released("Ignition"); }
        public static bool HornReleased(string original) { return Input.GetKeyUp(original) || Released("Horn"); }

        // IgnitionLogic.Update cranks only while the cursor is on the ignition key (isGlowing, set
        // by RaycastEnter/Exit); the patch passes that flag through here, so the held ignition key
        // cranks as well.
        public static bool IgnitionHovered(bool glowing) { return glowing || Held("Ignition"); }

        public static float WalkSpeed() { return Held("Run") ? RunningSpeed : WalkingSpeed; }

        // IgnitionLogic.Trigger (mouse click and the ignition key) tests "transform.parent.GetChild(1)"
        // for the key, but child 1 is the key's drop-off point, which always exists, so the game
        // starts without the key. With the mod the drop-off point counts only while the key (an
        // ObjectPickup, parented to it by ObjectPickup.DropOff) is in it (user, 2026-11-28).
        public static Transform KeyChild(Transform parent, int index)
        {
            Transform child = parent.GetChild(index);
            if (!On || index != 1 || child == null) { return child; }
            if (child.GetComponentInChildren(typeof(ObjectPickup)) != null) { return child; }
            Messages.Show("ExtraButtons.NoKey", "Extra buttons: ignition refused, no key inserted");
            return null;
        }
    }
}
