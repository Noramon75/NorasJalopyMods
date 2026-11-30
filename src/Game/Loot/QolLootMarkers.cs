using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Crate and wreck markers: a downward arrow above every unopened crate lying in the world and
    // above every wreck that still has an engine part or tyre on it, like Door icons above doors.
    // Crates tick from the start of BoxLogic.Update, locked crates (no BoxLogic, a padLock that
    // the crowbar breaks) from the start of padLock.Update; wrecks (abandonCar has no Update) get
    // a WreckMarker component from the start of abandonCar.Start.
    public static class QolLootMarkers
    {
        public const string MarkerName = "NorasJalopyModsLootMarker";
        // Fully visible within NearDistance of the camera (game units, about 2.5 per metre: about
        // 100 m), faint (FarAlpha) up to MaxDistance (about 300 m).
        public const float NearDistance = 250f;
        public const float MaxDistance = 750f;
        const float FarAlpha = 0.25f;
        // The arrow keeps about the same size on the screen: height = distance * ScreenShare,
        // never below MinHeight (game units).
        const float ScreenShare = 0.035f;
        const float MinHeight = 0.6f;
        const float Gap = 0.4f;          // between the top of the object and the arrow
        const int FontSize = 64;
        static readonly Color CrateColor = new Color(1f, 0.82f, 0.2f);
        static readonly Color LockedCrateColor = new Color(0.35f, 0.75f, 1f);
        internal static readonly Color WreckColor = new Color(1f, 0.5f, 0.15f);

        static bool? on;
        static Font font;

        static bool On
        {
            get
            {
                if (on == null) { on = Settings.On(ModKeys.LootMarkers); }
                return on.Value;
            }
        }

        // Start of BoxLogic.Update. BoxLogic sits on a child of the crate; debugOpen turns true
        // once it has been opened.
        public static void Crate(BoxLogic box)
        {
            if (!On) { return; }
            Transform crate = box.transform.parent;
            if (crate == null) { return; }
            CrateTick(crate, !box.debugOpen, CrateColor, "Markers: crate");
        }

        // Start of padLock.Update. Breaking the lock sends "Open" to the crate (BoxContents.Open),
        // which removes the crate's rigidbody.
        public static void LockedCrate(padLock padlock)
        {
            if (!On || padlock.crateParent == null) { return; }
            Transform crate = padlock.crateParent.transform;
            CrateTick(crate, crate.rigidbody != null, LockedCrateColor, "Markers: locked crate");
        }

        // A crate lies free in the world while it is its own root (not in the boot or the hands).
        static void CrateTick(Transform crate, bool closed, Color color, string message)
        {
            bool show = closed && crate.root == crate;
            // Measured only near the camera: the crate may move (pushed, carried, thrown).
            Camera cam = Camera.main;
            show = show && cam != null && Vector3.Distance(cam.transform.position, crate.position) < MaxDistance + 5f;
            Bounds bounds = default(Bounds);
            show = show && TopOf(crate, out bounds);
            Tick(crate, show, bounds, color, message);
        }

        // Start of abandonCar.Start (the wreck's spawn coroutine).
        public static void Wreck(abandonCar wreck)
        {
            if (!On || wreck.GetComponent(typeof(WreckMarker)) != null) { return; }
            wreck.gameObject.AddComponent(typeof(WreckMarker));
        }

        internal static void Tick(Transform target, bool show, Bounds bounds, Color color, string message)
        {
            Transform marker = target.Find(MarkerName);
            Camera cam = Camera.main;
            if (show && cam != null)
            {
                Vector3 top = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
                float distance = Vector3.Distance(cam.transform.position, top);
                show = distance < MaxDistance;
                if (show)
                {
                    if (marker == null)
                    {
                        marker = Create(target, color);
                        if (marker == null) { return; }
                        Log(Level.Debug, message);
                    }
                    if (!marker.gameObject.activeSelf) { marker.gameObject.SetActive(true); }
                    float height = Mathf.Max(MinHeight, distance * ScreenShare);
                    // A slow bob makes the arrow easier to spot.
                    float bob = (Mathf.Sin(Time.time * 3f) + 1f) * 0.1f * height;
                    marker.position = top + Vector3.up * (Gap + bob);
                    marker.rotation = Quaternion.LookRotation(marker.position - cam.transform.position);
                    Vector3 parentScale = target.lossyScale;
                    marker.localScale = new Vector3(1f / NonZero(parentScale.x), 1f / NonZero(parentScale.y), 1f / NonZero(parentScale.z));
                    TextMesh text = marker.GetComponent(typeof(TextMesh)) as TextMesh;
                    // About FontSize * characterSize / 10 game units per line.
                    if (text != null)
                    {
                        text.characterSize = height * 10f / FontSize;
                        float alpha = distance < NearDistance ? 1f : FarAlpha;
                        if (text.color.a != alpha) { text.color = new Color(color.r, color.g, color.b, alpha); }
                    }
                    return;
                }
            }
            if (marker != null && marker.gameObject.activeSelf) { marker.gameObject.SetActive(false); }
        }

        // The highest point of the object's renderers, without the marker itself.
        internal static bool TopOf(Transform target, out Bounds bounds)
        {
            bounds = default(Bounds);
            bool found = false;
            Component[] renderers = target.GetComponentsInChildren(typeof(Renderer));
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = (Renderer)renderers[i];
                if (r.gameObject.name == MarkerName || !r.enabled) { continue; }
                if (!found) { bounds = r.bounds; found = true; }
                else { bounds.Encapsulate(r.bounds); }
            }
            return found;
        }

        static Transform Create(Transform parent, Color color)
        {
            if (font == null) { font = Resources.GetBuiltinResource(typeof(Font), "Arial.ttf") as Font; }
            if (font == null) { return null; }
            GameObject go = new GameObject(MarkerName);
            go.AddComponent(typeof(MeshRenderer));
            TextMesh text = go.AddComponent(typeof(TextMesh)) as TextMesh;
            text.font = font;
            text.fontSize = FontSize;
            text.text = "▼";
            text.anchor = TextAnchor.LowerCenter;
            text.alignment = TextAlignment.Center;
            text.color = color;
            go.renderer.material = font.material;
            go.transform.parent = parent;
            return go.transform;
        }

        static float NonZero(float v) { return Mathf.Abs(v) < 0.0001f ? 1f : v; }
    }

    // On a wreck: the marker while an engine part or tyre is still on it. The parts and tyres are
    // children of the wreck until they are taken; the boot's contents are loose and not counted.
    public class WreckMarker : MonoBehaviour
    {
        const float CheckInterval = 1f;
        float nextCheck;
        bool hasParts;
        bool hasBounds;
        Bounds bounds;

        void Update()
        {
            if (Time.time >= nextCheck)
            {
                nextCheck = Time.time + CheckInterval;
                hasParts = GetComponentsInChildren(typeof(EngineComponent)).Length > 0;
                // The body does not move; its top is measured once, after the parts have spawned.
                if (hasParts && !hasBounds) { hasBounds = QolLootMarkers.TopOf(transform, out bounds); }
            }
            QolLootMarkers.Tick(transform, hasParts && hasBounds, bounds, QolLootMarkers.WreckColor, "Markers: wreck");
        }
    }
}
