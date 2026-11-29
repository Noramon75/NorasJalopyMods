using System;
using UnityEngine;

namespace NorasJalopyMods
{
    // Automatic ignition (docs/driving.md#automatic-ignition). Prefix Tick(this) in
    // IgnitionLogic.Update (the ignition exists once, in the player's car). In the driver's seat
    // with the key inserted and the engine off, pressing the game's accelerate or reverse key
    // (mainMenu.assignedInputStrings[8..11]) sends the ignition the "Trigger" message of a mouse
    // click; while that key is held, the ignition's hold, release and "cursor on the key" checks
    // (the ExtraButtons.IgnitionHeld/IgnitionReleased/IgnitionHovered hooks) count it like the held
    // mouse button, so the game cranks and decides the start itself (battery, fuel, parts, the
    // random hold time). Once the engine runs with the key still held, the steering wheel gets its
    // "Trigger" message, which enters driving mode through CarLogic.DrivingGo.
    public static class AutoIgnition
    {
        // mainMenu.assignedInputStrings: 8/9 accelerate, 10/11 reverse (WheelScriptPC.TorqueControle).
        const int FirstKey = 8, LastKey = 11;
        // Trigger turns the key to position 1 a frame later; if it never does, the game refused.
        const float ReactTime = 1f;

        static bool? on;
        static mainMenu menu;
        static RigidbodyController player;

        // The start this mod began; null while idle.
        static IgnitionLogic cranking;
        static float startTime;
        static bool sawTurned;      // the key reached position 1 (currentPos) during this start
        static bool releasedEarly;  // the key was let go before the engine ran
        static bool engineReported;
        static int releaseFrame;    // first frame without a held key, or -1

        static bool On
        {
            get
            {
                if (on == null) { on = Settings.On(ModKeys.AutoIgnition); }
                return on.Value;
            }
        }

        public static void Tick(IgnitionLogic ignition)
        {
            if (!On || (object)ignition == null) { return; }
            try
            {
                if (cranking != null) { Follow(ignition); return; }
                if (AnyKey(true)) { Start(ignition); }
            }
            catch (Exception e)
            {
                cranking = null;
                Settings.Log("automatic ignition: " + e.Message);
            }
        }

        static void Start(IgnitionLogic ignition)
        {
            if (ExtraButtons.GamePaused()) { return; }
            if (player == null) { player = UnityEngine.Object.FindObjectOfType(typeof(RigidbodyController)) as RigidbodyController; }
            bool driving = player != null && player.driving;
            // The driver's seat is the one the game's Trigger checks (IgnitionLogic.seatObj).
            SeatLogic seat = ignition.seatObj == null ? null : ignition.seatObj.GetComponent(typeof(SeatLogic)) as SeatLogic;
            if (!driving && (seat == null || !seat.isSat)) { Show("NoSeat", "not in the driver's seat"); return; }
            CarLogic car = Car(ignition);
            if (car == null) { return; }
            if (car.engineOn)
            {
                // Driving: the key is just the throttle. Seated with the engine on: nothing to do.
                if (!driving) { Show("Running", "the engine is running"); }
                return;
            }
            if (ignition.currentPos != 0) { Show("Busy", "the ignition is busy"); return; }
            if (ignition.preventIgnition) { Show("Blocked", "the ignition is blocked (border)"); return; }
            if (!KeyInserted(ignition)) { Show("NoKey", "no key inserted"); return; }
            // IgnitionLogic.Trigger does nothing while hand slot 1 holds anything.
            var hands = Camera.main == null ? null : Camera.main.GetComponent(typeof(DragRigidbody)) as DragRigidbody;
            if (hands != null && hands.isHolding1 != null) { Show("Hand", "hand not empty"); return; }

            cranking = ignition;
            startTime = Time.time;
            sawTurned = releasedEarly = engineReported = false;
            releaseFrame = -1;
            Show("Crank", "turning the key");
            ignition.gameObject.SendMessage("Trigger", SendMessageOptions.DontRequireReceiver);
        }

        static void Follow(IgnitionLogic ignition)
        {
            if (ignition != cranking) { return; }
            CarLogic car = Car(ignition);
            bool held = AnyKey(false);
            if (car != null && car.engineOn)
            {
                if (!engineReported)
                {
                    engineReported = true;
                    Show("Started", "engine started");
                    if (held) { EnterDrivingMode(ignition, car); }
                }
                // Hold the session one more frame after the release, so the game's release check
                // (IgnitionReleased) sees it and clears isTriggered as after a mouse release.
                if (!held)
                {
                    if (releaseFrame < 0) { releaseFrame = Time.frameCount; }
                    else if (Time.frameCount > releaseFrame) { cranking = null; }
                }
                return;
            }
            if (!held && !sawTurned) { releasedEarly = true; }
            if (ignition.currentPos == 1)
            {
                sawTurned = true;
                if (!held) { releasedEarly = true; }
            }
            else if (sawTurned)
            {
                // Key back at 0: released (TurnBackKey) or a failed start (TurnBack).
                Show("Ended", releasedEarly ? "start attempt ended, key released" : "the engine did not start");
                cranking = null;
            }
            else if (Time.time - startTime > ReactTime)
            {
                Show("NoReaction", "the ignition did not react");
                cranking = null;
            }
        }

        // The steering wheel's click (WheelLogic.Trigger): with the engine on and the handbrake
        // lever at 0 (applied) it calls CarLogic.DrivingGo; at 1 it would call DrivingStop, and at
        // the border or with preventHandBrake it plays the error sound, so those cases are skipped.
        static void EnterDrivingMode(IgnitionLogic ignition, CarLogic car)
        {
            if (player != null && player.driving) { return; }
            GameObject wheelObj = ignition.steeringWheel;
            WheelLogic wheel = wheelObj == null ? null : wheelObj.GetComponent(typeof(WheelLogic)) as WheelLogic;
            if (wheel == null) { return; }
            HandbrakeLogic handbrake = wheel.handBrake == null ? null : wheel.handBrake.GetComponent(typeof(HandbrakeLogic)) as HandbrakeLogic;
            if (handbrake == null || handbrake.currentPos != 0) { Show("NoDrive", "driving mode not entered (handbrake lever busy)"); return; }
            if (car.preventHandBrake) { Show("NoDrive", "driving mode not entered (handbrake blocked)"); return; }
            if (wheel.director == null) { wheel.director = GameObject.FindWithTag("Director"); }
            Director director = wheel.director == null ? null : wheel.director.GetComponent(typeof(Director)) as Director;
            if (director != null && director.isSatAtBorder) { Show("NoDrive", "driving mode not entered (border)"); return; }
            Show("Drive", "driving mode on");
            wheelObj.SendMessage("Trigger", SendMessageOptions.DontRequireReceiver);
        }

        static CarLogic Car(IgnitionLogic ignition)
        {
            return ignition.carLogic == null ? null : ignition.carLogic.GetComponent(typeof(CarLogic)) as CarLogic;
        }

        // The key's drop-off point is child 1 of the ignition's parent (the game's own test in
        // IgnitionLogic.Trigger); the key counts only while an ObjectPickup is under it, as in
        // ExtraButtons.KeyChild.
        static bool KeyInserted(IgnitionLogic ignition)
        {
            Transform parent = ignition.transform.parent;
            if (parent == null || parent.childCount < 2) { return false; }
            return parent.GetChild(1).GetComponentInChildren(typeof(ObjectPickup)) != null;
        }

        // Down: a key went down this frame; otherwise: a key is held. Only the keyboard keys of the
        // game's binding; the gamepad's axes are not read.
        static bool AnyKey(bool down)
        {
            if (menu == null) { menu = Camera.main == null ? null : Camera.main.GetComponent(typeof(mainMenu)) as mainMenu; }
            string[] keys = menu == null ? null : menu.assignedInputStrings;
            if (keys == null) { return false; }
            for (int i = FirstKey; i <= LastKey && i < keys.Length; i++)
            {
                string key = keys[i];
                if (string.IsNullOrEmpty(key)) { continue; }
                try { if (down ? Input.GetKeyDown(key) : Input.GetKey(key)) { return true; } }
                catch (ArgumentException) { }
            }
            return false;
        }

        // For the ignition's hooks in ExtraButtons: the key counts as the held mouse button only
        // during a start this mod began.
        internal static bool Held() { return cranking != null && On && AnyKey(false); }

        // Released on every frame without a held key, not only on the key-up frame: a short tap
        // ends before Trigger turns the key to position 1 (a frame later), and the game's release
        // check needs currentPos == 1, so it would miss the key-up and leave the key turned.
        internal static bool Released() { return cranking != null && On && !AnyKey(false); }

        static void Show(string key, string text)
        {
            Messages.Show(ModKeys.AutoIgnition + "." + key, "Automatic ignition: " + text);
        }
    }
}
