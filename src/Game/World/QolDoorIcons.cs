using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Door icons: shows the game's animated exit sign (the sprite above the car door when exiting)
    // above every door that can be opened; with Open all doors also above locked doors. Called
    // from the start of EnvironmentDoors.Update() for each door.
    public static class QolDoorIcons
    {
        const string IconName = "NorasJalopyModsDoorIcon";
        const float MaxDistance = 30f;
        const float IconSize = 0.4f;     // world scale of the sprite; the car's own sign uses 0.5 locally
        const float AboveDoor = 0.3f;    // gap between the top of the door's collider and the icon
        // EnvironmentDoors sits on the door handle, in the plane of the door, so the frame or the
        // wall could hide the icon; it is pulled toward the camera.
        const float TowardCamera = 0.4f;
        const float SearchInterval = 2f;

        static bool? on;
        static bool showLocked;
        static GameObject template;      // DoorExitLogic.spriteTarget, the exit sign
        static Sprite[] frames;          // DoorExitLogic.sprites
        static float frameTime = 0.1f;   // DoorExitLogic.spriteTimerCheck
        static float nextSearch;

        public static void Tick(EnvironmentDoors door)
        {
            if (on == null)
            {
                on = Settings.On(ModKeys.DoorIcons);
                showLocked = Settings.On(ModKeys.OpenDoors);
            }
            if (!on.Value) { return; }
            Camera cam = Camera.main;
            Transform icon = door.transform.Find(IconName);
            bool show = cam != null && !door.open && (!door.isLocked || showLocked)
                && Vector3.Distance(cam.transform.position, door.transform.position) < MaxDistance;
            if (!show)
            {
                if (icon != null && icon.gameObject.activeSelf) { icon.gameObject.SetActive(false); }
                return;
            }
            if (icon == null)
            {
                if (!FindTemplate()) { Log(Level.Warn, "Door icons: the game's exit sign was not found"); return; }
                GameObject clone = (GameObject)Object.Instantiate(template);
                clone.name = IconName;
                icon = clone.transform;
                icon.parent = door.transform;
                Log(Level.Debug, "Door icons: icon added to " + door.name + (door.isLocked ? " (locked)" : ""));
            }
            if (!icon.gameObject.activeSelf) { icon.gameObject.SetActive(true); }

            // Above the door: top of its collider, else 2.2 m above its origin.
            Vector3 position = door.transform.position + Vector3.up * 2.2f;
            Collider c = door.collider;
            if (c == null) { c = door.GetComponentInChildren(typeof(Collider)) as Collider; }
            if (c != null)
            {
                Bounds b = c.bounds;
                position = new Vector3(b.center.x, b.max.y + AboveDoor, b.center.z);
            }
            Vector3 toCamera = cam.transform.position - position;
            toCamera.y = 0f;
            float distance = toCamera.magnitude;
            if (distance > 0.01f) { position += toCamera / distance * Mathf.Min(TowardCamera, distance / 2f); }
            icon.position = position;
            // Same orientation trick as DoorExitLogic: look at the camera with "up" pointing down
            // and a negative y scale. The local scale compensates the door's own scale.
            icon.LookAt(cam.transform.position, -Vector3.up);
            Vector3 parentScale = door.transform.lossyScale;
            icon.localScale = new Vector3(IconSize / NonZero(parentScale.x), -IconSize / NonZero(parentScale.y), IconSize / NonZero(parentScale.z));

            SpriteRenderer r = icon.GetComponent(typeof(SpriteRenderer)) as SpriteRenderer;
            if (r != null && frames != null && frames.Length > 0)
            {
                int frame = (int)(Time.time / frameTime) % frames.Length;
                if (r.sprite != frames[frame]) { r.sprite = frames[frame]; }
            }
        }

        static float NonZero(float v) { return Mathf.Abs(v) < 0.0001f ? 1f : v; }

        // The car's DoorExit object is inactive most of the time, so it is searched among all
        // loaded objects, including inactive ones and prefabs.
        static bool FindTemplate()
        {
            if (template != null) { return true; }
            if (Time.time < nextSearch) { return false; }
            nextSearch = Time.time + SearchInterval;
            Object[] all = Resources.FindObjectsOfTypeAll(typeof(DoorExitLogic));
            for (int i = 0; i < all.Length; i++)
            {
                DoorExitLogic exit = all[i] as DoorExitLogic;
                if (exit == null || exit.spriteTarget == null || exit.sprites == null || exit.sprites.Length == 0) { continue; }
                template = exit.spriteTarget;
                frames = exit.sprites;
                if (exit.spriteTimerCheck > 0.01f) { frameTime = exit.spriteTimerCheck; }
                return true;
            }
            return false;
        }
    }
}
