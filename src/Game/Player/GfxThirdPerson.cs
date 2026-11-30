using System.Collections;
using UnityEngine;

namespace NorasJalopyMods
{
    // Third-person view: while the player sits in the car, V switches between the game's view and a
    // camera behind and above the car. The view is moved only for rendering: OnPreCull sets the
    // third-person pose and the end of the frame puts the first-person pose back, so the game's
    // logic (interaction rays, mouse look, rain, sounds) always sees the seat. The mouse therefore
    // still aims from the seat in third person. The choice is kept while the player gets out and in
    // again (per game session).
    // While the view is behind the car, the crosshair and the hover cursors (hand, push, paint, ...)
    // are not shown, since they mark what the mouse aims at from the seat. They are the hardware
    // mouse cursor: the objects in DragRigidbody.cursors (VfAnimCursor of Assembly-CSharp, under the
    // scene object Cursors) set their texture with Cursor.SetCursor when the game activates one
    // per hover state (OnEnable) and when an animated one changes frame (Update); the crosshair is
    // one of them. So every frame after the game (LateUpdate) the cursor gets a transparent
    // texture; when the view returns to the seat the active cursor object sets its own again
    // (its OnEnable), and the game's switching was never touched.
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

        // V pressed an odd number of times: third person while seated.
        public static bool Active;

        // Start of RouteGenerator.Start (the game scene).
        public static void Attach(RouteGenerator rg)
        {
            if (!Settings.On(ModKeys.ThirdPerson)) { return; }
            Camera cam = Camera.main;
            if (cam == null || cam.GetComponent(typeof(ThirdPersonCamera)) != null) { return; }
            cam.gameObject.AddComponent(typeof(ThirdPersonCamera));
            Settings.Log("third person: attached to " + cam.name);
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

        // The car of the seat the player sits in, or null when not seated (or the game is paused).
        Transform SeatedCar()
        {
            if (Time.timeScale <= 0f) { return null; }
            Player.Controller(ref player);
            SeatLogic seat = player == null ? null : Player.Seat(player.seatObj);
            if (seat == null || !seat.isSat || seat.transform.parent == null) { return null; }
            // The travel book is tweened in front of the camera; it stays readable only in first person.
            if (map == null) { map = Object.FindObjectOfType(typeof(MapLogic)) as MapLogic; }
            if (map != null && map.isBookOpen) { return null; }
            return seat.transform.parent;
        }

        void Update()
        {
            if (Input.GetKeyDown(GfxThirdPerson.Key) && !QolExtraButtons.GamePaused() && SeatedCar() != null)
            {
                GfxThirdPerson.Active = !GfxThirdPerson.Active;
                Messages.Log(ModKeys.ThirdPerson, "Third-person view: " + (GfxThirdPerson.Active ? "on" : "off"));
            }
            bool hide = GfxThirdPerson.Active && SeatedCar() != null;
            if (hide != cursorsHidden) { HideCursors(hide); }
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
            Messages.Log(ModKeys.ThirdPerson + ".Cursors", "Third-person view: crosshair and cursors " + (hide ? "hidden" : "shown"));
        }

        void LateUpdate()
        {
            if (cursorsHidden) { Blank(); }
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
        }

        void OnPreCull()
        {
            if (!GfxThirdPerson.Active || moved) { return; }
            Transform car = SeatedCar();
            if (car == null) { return; }
            savedPosition = transform.position;
            savedRotation = transform.rotation;
            moved = true;
            Vector3 target = car.position + Vector3.up * GfxThirdPerson.LookAbove;
            Quaternion look = savedRotation * Quaternion.Euler(GfxThirdPerson.Tilt, 0f, 0f);
            Vector3 position = target - look * Vector3.forward * GfxThirdPerson.Distance;
            if (position.y < target.y + GfxThirdPerson.MinHeight) { position.y = target.y + GfxThirdPerson.MinHeight; }
            transform.position = position;
            transform.rotation = Quaternion.LookRotation(target - position);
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
