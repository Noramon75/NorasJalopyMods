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
    public static class ThirdPerson
    {
        public const string Key = "v";
        // Pose relative to the car (metres): behind the car's centre and above the ground under it,
        // looking at a point slightly above the centre. To be tuned in game (user, 2026-11-28: about
        // one car length behind and one car height above the car).
        public const float Behind = 6.5f;
        public const float Above = 3f;
        public const float LookAbove = 0.8f;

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

        void Start()
        {
            StartCoroutine(RestoreAtEndOfFrame());
        }

        // The car of the seat the player sits in, or null when not seated (or the game is paused).
        Transform SeatedCar()
        {
            if (Time.timeScale <= 0f) { return null; }
            if (player == null) { player = Object.FindObjectOfType(typeof(RigidbodyController)) as RigidbodyController; }
            if (player == null || player.seatObj == null) { return null; }
            SeatLogic seat = player.seatObj.GetComponent(typeof(SeatLogic)) as SeatLogic;
            if (seat == null || !seat.isSat || seat.transform.parent == null) { return null; }
            // The travel book is tweened in front of the camera; it stays readable only in first person.
            if (map == null) { map = Object.FindObjectOfType(typeof(MapLogic)) as MapLogic; }
            if (map != null && map.isBookOpen) { return null; }
            return seat.transform.parent;
        }

        void Update()
        {
            if (!Input.GetKeyDown(ThirdPerson.Key) || SeatedCar() == null) { return; }
            ThirdPerson.Active = !ThirdPerson.Active;
            Messages.Show(ModKeys.ThirdPerson, "Third-person view: " + (ThirdPerson.Active ? "on" : "off"));
        }

        void OnPreCull()
        {
            if (!ThirdPerson.Active || moved) { return; }
            Transform car = SeatedCar();
            if (car == null) { return; }
            savedPosition = transform.position;
            savedRotation = transform.rotation;
            moved = true;
            Vector3 forward = car.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f) { forward = Vector3.forward; }
            forward.Normalize();
            Vector3 target = car.position + Vector3.up * ThirdPerson.LookAbove;
            Vector3 position = car.position - forward * ThirdPerson.Behind + Vector3.up * ThirdPerson.Above;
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
