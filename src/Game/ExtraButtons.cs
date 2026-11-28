using UnityEngine;

namespace NorasJalopyMods
{
    // Extra buttons: keys for the dashboard controls in the driver's seat and a run key, with the
    // fixed keys of version 1.2 (rebinding follows in 2.2). The ignition needs the key inserted. The patch puts a prefix in each
    // control's Update() that calls Down(action) and then sends the control its click message
    // "Trigger"; the horn's and the ignition's "still held" / "released" checks are replaced by the
    // *Held / *Released methods, the ignition's "cursor on the key" check by IgnitionHovered; the
    // constant walking speed by WalkSpeed().
    public static class ExtraButtons
    {
        const float WalkingSpeed = 8f;   // RigidbodyController.FixedUpdate, game 1.0
        const float RunningSpeed = 16f;

        // Action names as passed by the patched controls -> Unity key names.
        static readonly string[] Actions = { "Handbrake", "HazardLights", "Horn", "Ignition", "Wipers", "Lights", "Radio", "Run" };
        static readonly string[] Keys = { "space", "f", "h", "j", "k", "l", "r", "left shift" };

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

        static string Key(string action)
        {
            for (int i = 0; i < Actions.Length; i++) { if (Actions[i] == action) { return Keys[i]; } }
            return null;
        }

        // The player sits in the driver's seat (SeatLogic.isSat of the controller's seat) or drives
        // (RigidbodyController.driving, after a click on the steering wheel), and the game runs.
        static bool InDriverSeat()
        {
            if (player == null) { player = Object.FindObjectOfType(typeof(RigidbodyController)) as RigidbodyController; }
            if (player == null || Time.timeScale <= 0f) { return false; }
            if (player.driving) { return true; }
            if (player.seatObj == null) { return false; }
            SeatLogic seat = player.seatObj.GetComponent(typeof(SeatLogic)) as SeatLogic;
            return seat != null && seat.isSat;
        }

        public static bool Down(string action)
        {
            if (!On) { return false; }
            string key = Key(action);
            if (key == null || !Input.GetKeyDown(key) || !InDriverSeat()) { return false; }
            Messages.Show("ExtraButtons." + action, "Extra buttons: " + action);
            return true;
        }

        static bool Held(string action) { return On && Input.GetKey(Key(action)); }
        static bool Released(string action) { return On && Input.GetKeyUp(Key(action)); }

        public static bool IgnitionHeld(string original) { return Input.GetKey(original) || Held("Ignition"); }
        public static bool IgnitionReleased(string original) { return Input.GetKeyUp(original) || Released("Ignition"); }
        public static bool HornReleased(string original) { return Input.GetKeyUp(original) || Released("Horn"); }

        // IgnitionLogic.Update cranks only while the cursor is on the ignition key (isGlowing, set
        // by RaycastEnter/Exit); the patch passes that flag through here, so the held ignition key
        // cranks as well.
        public static bool IgnitionHovered(bool glowing) { return glowing || Held("Ignition"); }

        public static float WalkSpeed() { return Held("Run") ? RunningSpeed : WalkingSpeed; }

        // RigidbodyController.FixedUpdate steers only while "grounded" (set by OnCollisionStay, cleared
        // every physics step). Running up stairs (the beach stairs, user 2026-11-28) the player hops
        // off each step and loses control; while the run key is held, the player still counts as
        // grounded for a short time after the last contact (assumption from the code, to be checked
        // in game).
        const float RunGroundGrace = 0.25f;
        static float lastGrounded = -1f;

        public static bool Grounded(bool grounded)
        {
            if (grounded) { lastGrounded = Time.time; return true; }
            return Held("Run") && lastGrounded >= 0f && Time.time - lastGrounded < RunGroundGrace;
        }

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
