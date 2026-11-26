using UnityEngine;

namespace JalopyMod
{
    // Extra buttons: keys for the dashboard controls in the driver's seat and a run key. The
    // patcher hooks these methods into the game (see lib/ExtraButtons.ps1): a prefix in each
    // control's Update() calls Down(action) and then sends the control its click message
    // "Trigger"; the horn's and the ignition's "still held" / "released" checks are replaced by
    // the *Held / *Released methods; the constant walking speed by WalkSpeed().
    public static class ExtraButtons
    {
        const float WalkingSpeed = 8f;   // RigidbodyController.FixedUpdate, game 1.0
        const float RunningSpeed = 16f;

        static RigidbodyController player;

        // The player sits in the driver's seat (SeatLogic.isSat of the controller's seat) or drives
        // (RigidbodyController.driving, after a click on the steering wheel), and the game runs.
        public static bool InDriverSeat()
        {
            if (player == null) { player = Object.FindObjectOfType(typeof(RigidbodyController)) as RigidbodyController; }
            if (player == null || Time.timeScale <= 0f) { return false; }
            if (player.driving) { return true; }
            if (player.seatObj == null) { return false; }
            SeatLogic seat = player.seatObj.GetComponent(typeof(SeatLogic)) as SeatLogic;
            return seat != null && seat.isSat;
        }

        public static bool Down(string action) { return KeyBindings.Down(action) && InDriverSeat(); }

        public static bool IgnitionHeld(string original) { return Input.GetKey(original) || KeyBindings.Held("Ignition"); }
        public static bool IgnitionReleased(string original) { return Input.GetKeyUp(original) || KeyBindings.Released("Ignition"); }
        public static bool HornReleased(string original) { return Input.GetKeyUp(original) || KeyBindings.Released("Horn"); }

        public static float WalkSpeed() { return KeyBindings.Held("Run") ? RunningSpeed : WalkingSpeed; }
    }
}
