using System.Collections;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Camera views: while the player sits in the car, V steps through the game's view, a
    // camera behind and above the car, and a bumper view in front of the front number plate. The
    // view is moved only for rendering: OnPreCull sets the pose and the end of the frame puts the
    // first-person pose back, so the game's logic (interaction rays, mouse look, rain, sounds)
    // always sees the seat. The mouse therefore still aims from the seat behind the car. The choice
    // is kept while the player gets out and in again and in the save, and so is the look from
    // the seat while an outside view is chosen (KeepLook). Getting in shows the game's tween into
    // the seat first (arrived).
    // The bumper view looks straight ahead along the car and does not follow the mouse: mouse look
    // is held still meanwhile (both MouseLook sensitivities 0), so the seat's view has not moved
    // when the player switches back. The bull bar extra stands in front of the number plate; its
    // renderer is off while this camera renders (its mesh holds the frame and the three lamps as one
    // piece, so they go together; from the plate the lamps are above and behind the camera anyway).
    // While the view is behind the car or at the bumper, the crosshair and the hover cursors (hand,
    // push, paint, ...) are not shown, since they mark what the mouse aims at from the seat. They are the hardware
    // mouse cursor: the objects in DragRigidbody.cursors (VfAnimCursor of Assembly-CSharp, under the
    // scene object Cursors) set their texture with Cursor.SetCursor when the game activates one
    // per hover state (OnEnable) and when an animated one changes frame (Update); the crosshair is
    // one of them. So every frame after the game (LateUpdate) the cursor gets a transparent
    // texture; when the view returns to the seat the active cursor object sets its own again
    // (its OnEnable), and the game's switching was never touched.
    // Held items are not drawn in the outside views (ShowHeldItems).
    public static class GfxThirdPerson
    {
        public const string Key = "v";
        // The camera orbits a point slightly above the car's origin at this distance (metres),
        // in the direction the player looks from the seat (mouse look), tilted down by Tilt degrees:
        // looking ahead puts it behind and above the car (about one car length
        // behind and one car height above). The car model's own axes are not used; its forward
        // axis points sideways.
        public const float Distance = 7.2f;
        // 10 degrees (25 at first): lower, with more road ahead.
        public const float Tilt = 10f;
        public const float LookAbove = 0.8f;
        // Never lower than this above the orbit point (looking up from the seat).
        public const float MinHeight = 0.5f;

        // The bumper camera stands this far (world units) in front of the front number plate.
        public const float PlateAhead = 0.1f;
        // The engine's volume in the outside views (the game's: 1 in the seat with a window open,
        // 0.3 with all shut; an AudioSource goes no higher than 1).
        public const float BumperVolume = 1f;
        public const float BehindVolume = 0.7f;

        public const int Seat = 0;
        public const int Behind = 1;
        public const int Bumper = 2;
        // The view chosen with V (shown while seated). Kept in the save under SaveKey (Saved, Load),
        // so a loaded game starts in it.
        public static int View;
        const string SaveKey = "norasCameraView";

        // Behind the car (the Laika driver shows the whole figure there).
        public static bool Active { get { return View == Behind; } }

        // Start of RouteGenerator.Start (the game scene).
        public static void Attach(RouteGenerator rg)
        {
            if (!Settings.On(ModKeys.ThirdPerson)) { return; }
            Load();
            Camera cam = Camera.main;
            if (cam == null || cam.GetComponent(typeof(ThirdPersonCamera)) != null) { return; }
            cam.gameObject.AddComponent(typeof(ThirdPersonCamera));
            Log(Level.Info, "third person: attached to " + cam.name);
        }

        // End of mainMenu.SaveData (every save: bed, leaving to the title, the border). With the
        // mod off the key stays as it was, so the view is back when the mod is on again.
        public static void Saved(mainMenu menu)
        {
            if (!Settings.On(ModKeys.ThirdPerson)) { return; }
            try { ES2.Save(View, SaveKey); }
            catch (System.Exception e) { Log(Level.Error, "Camera views: saving the view failed: " + e.Message); }
        }

        static void Load()
        {
            try
            {
                if (!ES2.Exists(SaveKey)) { return; }
                int view = ES2.Load<int>(SaveKey);
                if (view < Seat || view > Bumper) { return; }
                View = view;
                Log(Level.Debug, "Camera views: view from the save: " + Name(view));
            }
            catch (System.Exception e) { Log(Level.Error, "Camera views: loading the view failed: " + e.Message); }
        }

        public static string Name(int view)
        {
            return view == Behind ? "behind the car" : view == Bumper ? "bumper" : "seat";
        }
    }

    // On the player camera.
    public class ThirdPersonCamera : MonoBehaviour
    {
        RigidbodyController player;
        MapLogic map;
        bool moved;
        Vector3 savedPosition;
        Quaternion savedRotation;
        bool cursorsHidden;
        Texture2D blank;

        void Start()
        {
            StartCoroutine(RestoreAtEndOfFrame());
        }

        // The seat the player sits in (also while getting in), or null.
        SeatLogic CurrentSeat()
        {
            Player.Controller(ref player);
            SeatLogic seat = player == null ? null : Player.Seat(player.seatObj);
            return seat == null || !seat.isSat || seat.transform.parent == null ? null : seat;
        }

        // The car of the seat the player sits in, or null when not seated. The view stays while the game is paused (the pause menu, the debug console).
        Transform SeatedCar()
        {
            SeatLogic seat = CurrentSeat();
            if (seat == null) { return null; }
            // The travel book is tweened in front of the camera; it stays readable only in first person.
            if (map == null) { map = Object.FindObjectOfType(typeof(MapLogic)) as MapLogic; }
            if (map != null && map.isBookOpen) { return null; }
            return seat.transform.parent;
        }

        // Getting in, the game tweens the player from where they stood into the seat (SeatLogic.Trigger,
        // isSat true from its start) and gives control back at the end (RestoreControl). That tween
        // is shown from the seat as in the game; the outside view takes over once the player is
        // settled (KeepLook) and stays until they get out again, also while the travel book or the
        // Laika manual takes mouse look away for a moment.
        bool arrived;

        // The car to show from outside: seated and arrived, or null.
        Transform ViewCar()
        {
            return arrived ? SeatedCar() : null;
        }

        void Update()
        {
            if (Input.GetKeyDown(GfxThirdPerson.Key) && !QolExtraButtons.GamePaused() && SeatedCar() != null)
            {
                GfxThirdPerson.View = (GfxThirdPerson.View + 1) % 3;
                Log(Level.Info, "Camera views: " + Name(GfxThirdPerson.View));
            }
            KeepLook();
            bool seated = ViewCar() != null;
            // The pause menu (and the mod menu, the debug console) needs the pointer, and so does
            // everything the game unlocks the cursor for (travel book, Laika manual, letters:
            // Screen.lockCursor false): shown then, hidden again after it in the outside views.
            bool hide = GfxThirdPerson.View != GfxThirdPerson.Seat && seated && !QolExtraButtons.GamePaused() && Screen.lockCursor;
            if (hide != cursorsHidden) { HideCursors(hide); }
            HoldLook(GfxThirdPerson.View == GfxThirdPerson.Bumper && seated);
            Transform car = GfxThirdPerson.View != GfxThirdPerson.Seat ? ViewCar() : null;
            bool reading = (!Screen.lockCursor && !QolExtraButtons.GamePaused()) || QolExtraButtons.BookInUse();
            ShowHeldItems(car == null || !HasPose(car) || reading);
        }

        // Held items are drawn by a second camera below this one (PickUpCamera, layer "PickUp",
        // which ObjectPickup gives an item in the hand), on top of the picture; it stays at the
        // seat, so in the outside views the items floated in a corner of the screen. It is off
        // while an outside view is shown and on again in the seat view. The travel book and the
        // Laika manual are drawn by it too while they are read (MagazineLogic puts its pages on
        // the layer), so it stays on while one is open or flying back and while the game has unlocked the
        // cursor for something to click with the pointer (book, manual, letters).
        Camera itemCamera;
        bool itemsHidden;

        void ShowHeldItems(bool show)
        {
            if (show != itemsHidden) { return; }
            if (itemCamera == null)
            {
                Transform t = transform.Find("PickUpCamera");
                itemCamera = t == null ? null : t.camera;
                if (itemCamera == null) { return; }
            }
            itemCamera.enabled = show;
            itemsHidden = !show;
            Log(Level.Debug, "Camera views: held items " + (show ? "shown" : "hidden"));
        }

        // The look from the seat is what the outside views follow (yaw and pitch of mouse look).
        // Sitting down, the game turns the player to the car's front (SeatLogic.Trigger) and keeps
        // the pitch from walking, so the view behind the car jumped back to straight behind and,
        // after looking down at the door, stood steep above the car. While an outside view is
        // chosen, a player who sits down gets the look of the last time seated back; the first time
        // in a scene (after a load) he keeps the game's turn to the front and looks level. The
        // seat's own forward axis is not the car's front: a yaw of 0 there looks backwards. In the
        // seat view the game's behavior stays.
        bool settled;
        bool haveLook;
        float keptYaw;
        float keptPitch;
        static readonly System.Reflection.FieldInfo PitchField = typeof(MouseLook).GetField("rotationY", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        void KeepLook()
        {
            Transform body = transform.parent;
            MouseLook pitchLook = GetComponent(typeof(MouseLook)) as MouseLook;
            SeatLogic seat = SeatedCar() == null || player == null ? null : Player.Seat(player.seatObj);
            // Settled: SeatLogic.RestoreControl has put the player under the seat and given mouse
            // look back, the end of the sit-down tween.
            bool now = seat != null && body != null && seat.seatLoc != null && body.parent == seat.seatLoc && pitchLook != null && pitchLook.enabled && PitchField != null;
            if (now && !settled && GfxThirdPerson.View != GfxThirdPerson.Seat)
            {
                float yaw = haveLook ? keptYaw : body.localEulerAngles.y;
                float pitch = haveLook ? keptPitch : 0f;
                body.localRotation = Quaternion.Euler(0f, yaw, 0f);
                PitchField.SetValue(pitchLook, pitch);
                transform.localEulerAngles = new Vector3(-pitch, 0f, 0f);
                Log(Level.Debug, "Camera views: look on sitting down " + (haveLook ? "as when last seated" : "level, the game's turn to the front") + " (yaw " + yaw.ToString("0") + ", pitch " + pitch.ToString("0") + ")");
            }
            if (now)
            {
                keptYaw = body.localEulerAngles.y;
                keptPitch = (float)PitchField.GetValue(pitchLook);
                haveLook = true;
            }
            settled = now;
            if (CurrentSeat() == null) { arrived = false; }
            else if (now && !arrived)
            {
                arrived = true;
                if (GfxThirdPerson.View != GfxThirdPerson.Seat) { Log(Level.Debug, "Camera views: seated, " + Name(GfxThirdPerson.View) + " again"); }
            }
        }

        static string Name(int view)
        {
            return GfxThirdPerson.Name(view);
        }

        // Mouse look of the camera (pitch) and the player (yaw).
        MouseLook[] looks;
        float[] lookX;
        float[] lookY;
        bool lookHeld;

        // Holds mouse look still by zeroing its sensitivities, and gives them back. A sensitivity the
        // game sets meanwhile (the options page) is kept and given back instead.
        void HoldLook(bool hold)
        {
            if (!hold && !lookHeld) { return; }
            if (looks == null)
            {
                looks = new[] { GetComponent(typeof(MouseLook)) as MouseLook, transform.parent == null ? null : transform.parent.GetComponent(typeof(MouseLook)) as MouseLook };
                lookX = new float[looks.Length];
                lookY = new float[looks.Length];
            }
            for (int i = 0; i < looks.Length; i++)
            {
                MouseLook look = looks[i];
                if (look == null) { continue; }
                if (hold)
                {
                    if (look.sensitivityX != 0f) { lookX[i] = look.sensitivityX; look.sensitivityX = 0f; }
                    if (look.sensitivityY != 0f) { lookY[i] = look.sensitivityY; look.sensitivityY = 0f; }
                }
                else
                {
                    if (look.sensitivityX == 0f) { look.sensitivityX = lookX[i]; }
                    if (look.sensitivityY == 0f) { look.sensitivityY = lookY[i]; }
                }
            }
            if (hold != lookHeld) { Log(Level.Debug, "Camera views: mouse look " + (hold ? "held" : "free")); }
            lookHeld = hold;
        }

        void HideCursors(bool hide)
        {
            cursorsHidden = hide;
            if (hide) { Blank(); }
            else
            {
                // The active cursor object sets its texture again.
                DragRigidbody hands = PlayerHands.Get();
                if (hands != null && hands.cursors != null)
                {
                    foreach (GameObject cursor in hands.cursors)
                    {
                        if (cursor != null && cursor.activeInHierarchy) { cursor.SendMessage("OnEnable", SendMessageOptions.DontRequireReceiver); }
                    }
                }
            }
            Log(Level.Debug, "Camera views: crosshair and cursors " + (hide ? "hidden" : "shown"));
        }

        void LateUpdate()
        {
            if (cursorsHidden) { Blank(); }
            Hear();
            UpdateInstruments();
        }

        CarLogic heardCar;

        // Engine sound in the outside views: the volume of the engine's AudioSource
        // (CarLogic.engineObject) is GfxThirdPerson.BumperVolume or BehindVolume, whatever the
        // windows; in the seat the game sets it, 1 with a window or door open (HigherEngineAudio)
        // and 0.3 with all shut (LowerEngineAudio), and on the way back its value for the car's
        // state (isQuietAudio) is set again. The AudioListener on this camera stays where the seat
        // is (the camera moves only for rendering, after the frame's audio update), so the other
        // sounds stay as in the seat.
        void Hear()
        {
            Transform car = GfxThirdPerson.View != GfxThirdPerson.Seat ? ViewCar() : null;
            CarLogic logic = car == null ? null : car.GetComponent(typeof(CarLogic)) as CarLogic;
            AudioSource engine = EngineSound(logic);
            if (engine == null) { HearSeat(); return; }
            heardCar = logic;
            engine.volume = GfxThirdPerson.View == GfxThirdPerson.Bumper ? GfxThirdPerson.BumperVolume : GfxThirdPerson.BehindVolume;
        }

        void HearSeat()
        {
            if (heardCar == null) { return; }
            AudioSource engine = EngineSound(heardCar);
            if (engine != null) { engine.volume = heardCar.isQuietAudio ? 0.3f : 1f; }
            heardCar = null;
        }

        static AudioSource EngineSound(CarLogic car)
        {
            return car == null || car.engineObject == null ? null : car.engineObject.GetComponent(typeof(AudioSource)) as AudioSource;
        }

        void Blank()
        {
            if (blank == null)
            {
                blank = new Texture2D(1, 1, TextureFormat.ARGB32, false);
                blank.SetPixel(0, 0, new Color(0f, 0f, 0f, 0f));
                blank.Apply();
            }
            Cursor.SetCursor(blank, Vector2.zero, CursorMode.Auto);
        }

        void OnDisable()
        {
            if (cursorsHidden) { HideCursors(false); }
            HoldLook(false);
            HearSeat();
            ShowHeldItems(true);
        }

        void OnPreCull()
        {
            if (GfxThirdPerson.View == GfxThirdPerson.Seat || moved) { return; }
            Transform car = ViewCar();
            if (car == null) { return; }
            Vector3 position;
            Quaternion rotation;
            if (!ViewPose(car, out position, out rotation)) { return; }
            savedPosition = transform.position;
            savedRotation = transform.rotation;
            moved = true;
            transform.position = position;
            transform.rotation = rotation;
            if (GfxThirdPerson.View == GfxThirdPerson.Bumper) { HideBullBar(); }
            if (hud != null && hud.Car == car && instruments.On) { hud.Show(camera); }
        }

        static readonly ModSwitch instruments = new ModSwitch(ModKeys.CameraHud);
        GfxCameraHud hud;
        // The car whose instruments could not be copied: not tried again for it until another
        // car is seated or the debug console asks for a rebuild.
        Transform hudFailedCar;

        // Camera views: instruments (GfxCameraHud), built for the car once it is first seen from
        // outside (here the camera stands at the seat: its position is the driver's eye), shown
        // and synced here, placed in OnPreCull. Hidden while the view has no pose (bumper view of a
        // car without front bumper), since OnPreCull then does not place it.
        void UpdateInstruments()
        {
            Transform car = GfxThirdPerson.View != GfxThirdPerson.Seat && instruments.On ? ViewCar() : null;
            if (car != null && (hud == null || hud.Car != car || GfxCameraHud.RebuildRequested)
                && (car != hudFailedCar || GfxCameraHud.RebuildRequested))
            {
                GfxCameraHud.RebuildRequested = false;
                if (hud != null) { hud.Destroy(); }
                hud = GfxCameraHud.Build(car, transform.position);
                hudFailedCar = hud == null ? car : null;
                if (hud == null) { return; }
            }
            if (hud != null) { hud.Refresh(car != null && hud.Car == car && HasPose(car)); }
        }

        bool HasPose(Transform car)
        {
            if (GfxThirdPerson.View != GfxThirdPerson.Bumper) { return true; }
            if (car != bumperCar) { FindFront(car); }
            return frontBumper != null && localForward != Vector3.zero;
        }

        // The pose of the chosen outside view, from the seat camera's pose (this transform outside
        // the render) and the car.
        bool ViewPose(Transform car, out Vector3 position, out Quaternion rotation)
        {
            if (GfxThirdPerson.View == GfxThirdPerson.Bumper) { return BumperPose(car, out position, out rotation); }
            Vector3 target = car.position + Vector3.up * GfxThirdPerson.LookAbove;
            Quaternion look = transform.rotation * Quaternion.Euler(GfxThirdPerson.Tilt, 0f, 0f);
            position = target - look * Vector3.forward * GfxThirdPerson.Distance;
            if (position.y < target.y + GfxThirdPerson.MinHeight) { position.y = target.y + GfxThirdPerson.MinHeight; }
            rotation = Quaternion.LookRotation(target - position);
            return true;
        }

        Transform bumperCar;
        Renderer frontBumper;
        Renderer frontPlate;
        Transform bullBar;
        // The car's forward and up in the car's own space (the model's axes are turned).
        Vector3 localForward;
        Vector3 localUp;
        readonly System.Collections.Generic.List<Renderer> hidden = new System.Collections.Generic.List<Renderer>();

        // In front of the front number plate, looking ahead along the car and turning with it:
        // the axes are the car's own (FindFront), so a car tilted far to a side or upside down
        // turns the view with it instead of making it jump to another axis.
        bool BumperPose(Transform car, out Vector3 position, out Quaternion rotation)
        {
            position = Vector3.zero;
            rotation = Quaternion.identity;
            if (!HasPose(car)) { return false; }
            Vector3 forward = car.TransformDirection(localForward);
            Vector3 plate = frontPlate != null ? frontPlate.bounds.center : frontBumper.bounds.center;
            position = plate + forward * GfxThirdPerson.PlateAhead;
            rotation = Quaternion.LookRotation(forward, car.TransformDirection(localUp));
            return true;
        }

        // The bull bar is not drawn for this camera (on again in OnPostRender).
        void HideBullBar()
        {
            hidden.Clear();
            if (bullBar != null && bullBar.gameObject.activeInHierarchy)
            {
                foreach (Renderer r in bullBar.GetComponentsInChildren(typeof(Renderer)))
                {
                    if (r.enabled) { r.enabled = false; hidden.Add(r); }
                }
            }
        }

        // The front bumper, the front number plate (of the plates, the one nearest the bumper), and
        // the bull bar's holder (Frame/UpgradeHolders/BullBar), by name below the car.
        void FindFront(Transform car)
        {
            bumperCar = car;
            frontBumper = null;
            frontPlate = null;
            Transform bumper = car.Find("Frontbumper");
            frontBumper = bumper == null ? null : bumper.renderer;
            bullBar = car.Find("UpgradeHolders/BullBar");
            localForward = Vector3.zero;
            if (frontBumper == null) { Log(Level.Warn, "Camera views: no front bumper on " + car.name); return; }
            // Up: the car holder's (FrameHolder, the car's root, is upright where the car model is
            // turned); forward: from the car's origin to the front bumper, square to up.
            Vector3 up = car.root.up;
            Vector3 front = frontBumper.bounds.center - car.position;
            Vector3 forward = front - Vector3.Project(front, up);
            if (forward.sqrMagnitude > 1e-6f)
            {
                localUp = car.InverseTransformDirection(up).normalized;
                localForward = car.InverseTransformDirection(forward.normalized).normalized;
            }
            float best = float.MaxValue;
            foreach (Renderer r in car.GetComponentsInChildren(typeof(Renderer), true))
            {
                if (!r.name.StartsWith("LicensePlate", System.StringComparison.Ordinal)) { continue; }
                float d = (r.bounds.center - frontBumper.bounds.center).sqrMagnitude;
                if (d < best) { best = d; frontPlate = r; }
            }
            Log(Level.Debug, "Camera views: bumper view at " + (frontPlate != null ? frontPlate.name : "the bumper") + (bullBar != null ? ", bull bar holder found" : ""));
        }

        void OnPostRender()
        {
            foreach (Renderer r in hidden) { if (r != null) { r.enabled = true; } }
            hidden.Clear();
        }

        // After every camera of the frame rendered (image effects read the pose in OnRenderImage,
        // after OnPostRender), the seat pose is restored before the next frame's logic runs.
        IEnumerator RestoreAtEndOfFrame()
        {
            while (true)
            {
                yield return new WaitForEndOfFrame();
                if (moved)
                {
                    transform.position = savedPosition;
                    transform.rotation = savedRotation;
                    moved = false;
                }
            }
        }
    }
}
