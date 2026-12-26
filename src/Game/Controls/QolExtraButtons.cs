using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Extra buttons: keys for the dashboard controls in the driver's seat and a run key. The keys
    // come from keys.ini (KeyBindings) and each action acts only in its mode (KeyBindingsFormat:
    // on foot, in the car, driving mode off or on). The ignition needs the key inserted. The patch puts a prefix in each
    // control's Update() that calls Down(action) and then sends the control its click message
    // "Trigger"; the horn's and the ignition's "still held" / "released" checks are replaced by the
    // *Held / *Released methods, the ignition's "cursor on the key" check by IgnitionHovered; the
    // constant walking speed by WalkSpeed().
    public static class QolExtraButtons
    {
        const float WalkingSpeed = 8f;   // RigidbodyController.FixedUpdate, game 1.0
        const float RunningSpeed = 16f;

        // The action names passed by the patched controls are the ids of KeyBindingsFormat.Actions.

        static readonly ModSwitch on = new ModSwitch(ModKeys.ExtraButtons);
        static RigidbodyController player;
        static mainMenu menu;

        static bool On
        {
            get
            {
                return on.On;
            }
        }

        // The player sits in the driver's seat (SeatLogic.isSat of the controller's seat) or drives
        // (RigidbodyController.driving, after a click on the steering wheel), and the game runs.
        internal static bool InDriverSeat()
        {
            Player.Controller(ref player);
            if (player == null || Time.timeScale <= 0f) { return false; }
            if (player.driving) { return true; }
            return Player.IsSat(player.seatObj);
        }

        // The pause menu or one of its pages is open, or the game is fading in or out of it.
        // mainMenu.Pause sets isPaused to 1 and fades Time.timeScale from 1 to 0 over 0.8 s; the
        // pages use 3 to 7, UnPause 2 and 0.8 s later 0. Only 0 is normal play.
        internal static bool GamePaused()
        {
            if (Time.timeScale < 1f) { return true; }
            if (menu == null) { menu = Object.FindObjectOfType(typeof(mainMenu)) as mainMenu; }
            return menu != null && menu.isPaused != 0;
        }

        static MapLogic map;
        static MagazineLogic manual;
        static float nextBookSearch;

        // The travel book or the Laika manual is in use: open (isBookOpen), or on its way out or back.
        // isBookOpen is cleared at the close key already (drop, get-out, Escape, or a mod's close),
        // while the book still flies back for about 1.5 s; the game gives the player's controls
        // back only at the end (ResumeCamera), so a key that acted earlier (handbrake, ignition)
        // let the car move under the book's world-space tween and the book stayed behind. So a
        // book also counts while it has a tween (iTween, from the opening until ResumeCamera is
        // sent) or its collider is off (PickUp disables it; the manual enables it again in
        // ResumeCamera). Both are inactive in the uncle's hand until he hands them over, so the
        // lookups miss them then; a missing one is looked for again at most once per second. The
        // manual is looked up by name (HelperPickUpKeys.Manual): the dealer's catalogues run
        // MagazineLogic as well.
        internal static bool BookInUse()
        {
            if ((map == null || manual == null) && Time.realtimeSinceStartup >= nextBookSearch)
            {
                nextBookSearch = Time.realtimeSinceStartup + 1f;
                if (map == null) { map = Object.FindObjectOfType(typeof(MapLogic)) as MapLogic; }
                if (manual == null) { manual = HelperPickUpKeys.Manual(); }
            }
            return (map != null && InUse(map, map.isBookOpen)) || (manual != null && InUse(manual, manual.isBookOpen));
        }

        static bool InUse(Component book, bool open)
        {
            if (open) { return true; }
            if (!book.gameObject.activeInHierarchy) { return false; }
            return (book.collider != null && !book.collider.enabled) || book.GetComponent(typeof(iTween)) != null;
        }

        // The action's mode is active now (never while paused: on foot would otherwise count, as
        // the player is not in the driver's seat then either). Driving mode is RigidbodyController.driving (set by
        // CarLogic.DrivingGo, cleared by DrivingStop); on foot is every moment outside the driver's seat.
        static bool ModeActive(string action)
        {
            KeyAction a = KeyBindingsFormat.Find(action);
            if (a == null || GamePaused()) { return false; }
            // While the travel book or the manual is open or flying back, only their own keys act
            // (to close them).
            if (action != "TravelBook" && action != "Manual" && BookInUse()) { return false; }
            // The title screen's Laika has a working radio; its key acts there too (no player then).
            if (action == "Radio" && OnTitleScreen()) { return true; }
            if (a.Mode == KeyMode.OnFoot) { return !InDriverSeat(); }
            if (!InDriverSeat()) { return false; }
            if (a.Mode == KeyMode.DrivingOn) { return player.driving; }
            if (a.Mode == KeyMode.DrivingOff) { return !player.driving; }
            return true;
        }

        // The title screen runs: its MainMenuBook exists (only looked up when a key went down).
        static bool OnTitleScreen()
        {
            Player.Controller(ref player);
            return player == null && Object.FindObjectOfType(typeof(MainMenuBook)) != null;
        }

        static bool AnyKey(string action, bool down)
        {
            string[] slots = HelperKeyBindings.Of(action);
            if (slots == null) { return false; }
            foreach (string key in slots)
            {
                if (key.Length > 0 && (down ? Input.GetKeyDown(key) : Input.GetKey(key))) { return true; }
            }
            return false;
        }

        // The key went down in the action's mode (no message: the per-instance hooks below check
        // the instance first, so a door that is not the driver's stays silent). Also used by Indicators.
        internal static bool Enabled { get { return On; } }

        internal static bool Pressed(string action) { return On && KeyDown(action); }

        // The same with the mod off: for a key of another mod (Torch).
        internal static bool KeyDown(string action) { return AnyKey(action, true) && ModeActive(action); }

        public static bool Down(string action)
        {
            if (!Pressed(action)) { return false; }
            Log(Level.Info, "Extra buttons: " + action);
            return true;
        }

        // The player's own car (the one the player sits in), and its driver's door; the other
        // cars and the uncle's doors have the same scripts.
        internal static bool OwnCar(Component c)
        {
            return player != null && player.seatObj != null && c.transform.root == player.seatObj.transform.root;
        }

        static SeatLogic Seat()
        {
            return player == null ? null : Player.Seat(player.seatObj);
        }

        static bool IsDriverDoor(GameObject door)
        {
            SeatLogic seat = Seat();
            return seat != null && door != null && door == seat.driverDoor;
        }

        // The hooks below are prefixes in the Update of the game's controls (docs/game/controls.md),
        // each sending the control the message "Trigger" its mouse click sends.
        public static void WiperSpray(WindowWiperSprayLogic spray)
        {
            if (!Pressed("WiperSpray") || !OwnCar(spray)) { return; }
            Log(Level.Info, "Extra buttons: wiper spray");
            spray.gameObject.SendMessage("Trigger");
        }

        public static void DriverDoor(DoorLogic door)
        {
            if (!Pressed("DriverDoor") || !OwnCar(door) || !IsDriverDoor(door.gameObject)) { return; }
            // In driving mode the key closes a door left open and never opens one.
            if (player.driving && !door.open) { return; }
            Log(Level.Info, "Extra buttons: driver's door");
            door.gameObject.SendMessage("Trigger");
        }

        public static void DriverWindow(WindowLogic window)
        {
            if (!Pressed("DriverWindow") || !OwnCar(window) || window.isUncleWindow || !IsDriverDoor(window.doorScriptTrgt)) { return; }
            Log(Level.Info, "Extra buttons: driver's window");
            window.gameObject.SendMessage("Trigger");
        }

        // The exit sign of the open driver's door is active only while the door is open and the
        // player sits (DoorLogic.Trigger), so its Update runs only when the game offers the exit.
        public static void GetOut(DoorExitLogic exit)
        {
            if (!Pressed("GetOut") || !OwnCar(exit)) { return; }
            if (!Player.IsSat(exit.seatObj)) { return; }
            Log(Level.Info, "Extra buttons: get out");
            exit.gameObject.SendMessage("Trigger");
        }

        // The key into the ignition, from the ignition's Update (it exists once, in the player's
        // car). Error sound as IgnitionLogic plays it when the engine is on or no key can be reached.
        public static void InsertKeyPressed(IgnitionLogic ignition)
        {
            if (!Pressed("InsertKey") || !OwnCar(ignition)) { return; }
            try
            {
                var car = ignition.carLogic == null ? null : ignition.carLogic.GetComponent(typeof(CarLogic)) as CarLogic;
                if (car != null && car.engineOn) { ErrorSound(ignition, "the engine is on"); return; }
                QolInsertKey.Result result = QolInsertKey.Insert();
                if (result == QolInsertKey.Result.NoKey) { ErrorSound(ignition, "no key within reach"); }
                else if (result == QolInsertKey.Result.AlreadyIn) { Log(Level.Debug, "Extra buttons: the key is already in"); }
            }
            catch (System.Exception e) { Log(Level.Error, "insert key: " + e.Message); }
        }

        static void ErrorSound(IgnitionLogic ignition, string why)
        {
            Log(Level.Debug, "Extra buttons: key not inserted, " + why);
            var source = ignition.engineObject == null ? null : ignition.engineObject.GetComponent(typeof(AudioSource)) as AudioSource;
            if (source != null) { source.PlayOneShot(ignition.errorAudio, 0.7f); }
        }

        // The key test comes first: the mode check looks the player up and must not run every frame.
        static bool Held(string action) { return On && AnyKey(action, false) && ModeActive(action); }

        // A release counts in every mode, so a key held when the mode ends is not missed.
        static bool Released(string action)
        {
            if (!On) { return false; }
            string[] slots = HelperKeyBindings.Of(action);
            if (slots == null) { return false; }
            foreach (string key in slots)
            {
                if (key.Length > 0 && Input.GetKeyUp(key)) { return true; }
            }
            return false;
        }

        // Engine starts when accelerating uses the same three ignition hooks for the accelerate and reverse keys
        // (QolAutoIgnition.Held/Released), with or without this mod switched on.
        public static bool IgnitionHeld(string original) { return Input.GetKey(original) || Held("Ignition") || QolAutoIgnition.Held(); }
        public static bool IgnitionReleased(string original) { return Input.GetKeyUp(original) || Released("Ignition") || QolAutoIgnition.Released(); }
        public static bool HornReleased(string original) { return Input.GetKeyUp(original) || Released("Horn"); }

        // IgnitionLogic.Update cranks only while the cursor is on the ignition key (isGlowing, set
        // by RaycastEnter/Exit); the patch passes that flag through here, so the held ignition key
        // cranks as well.
        public static bool IgnitionHovered(bool glowing) { return glowing || Held("Ignition") || QolAutoIgnition.Held(); }

        // The game drops the held item on assignedInputStrings[18]/[19] (the key page) and also on the
        // input manager's "Drop" button, which is fixed to Q. With the mod on that button is ignored,
        // so Q follows the binding like every other key. Other buttons pass.
        public static bool DropButton(string name)
        {
            if (name == "Drop" && On) { return false; }
            return Input.GetButtonDown(name);
        }

        public static float WalkSpeed() { return Held("Run") ? RunningSpeed : WalkingSpeed; }

        // IgnitionLogic.Trigger (mouse click and the ignition key) tests "transform.parent.GetChild(1)"
        // for the key, but child 1 is the key's drop-off point, which always exists, so the game
        // starts without the key. With the mod the drop-off point counts only while the key (an
        // ObjectPickup, parented to it by ObjectPickup.DropOff) is in it.
        public static Transform KeyChild(Transform parent, int index)
        {
            Transform child = parent.GetChild(index);
            if (!On || index != 1 || child == null) { return child; }
            if (child.GetComponentInChildren(typeof(ObjectPickup)) != null) { return child; }
            Log(Level.Debug, "Extra buttons: ignition refused, no key inserted");
            return null;
        }
    }
}
