using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Draws the markers above crates, wrecks, and town buildings after the player camera's image
    // effects. The game's fog (GlobalFog) is laid over the finished picture by the distance of what
    // stands behind a marker, since a text writes no depth: against the night sky it would turn a
    // letter almost black. The markers therefore have a layer of their own, which the player camera
    // leaves out and this camera alone draws on top of its picture.
    public class MarkerCamera : MonoBehaviour
    {
        // The game names no layer above 25 and puts nothing on this one.
        internal const int Layer = 30;
        const string CameraName = "NorasJalopyModsMarkerCamera";
        // Above the player camera (0) and below the camera of the held items (1).
        const float DepthStep = 0.01f;
        // Farther than any marker shows (QolLootMarkersRules, 500 m of 2.5 game units).
        const float Far = 2000f;
        // Local y of the top eyelid (mainMenu.topEyeLid): 0.75 open, 0.65 in the pause menu, 0.5 closed.
        const float LidClosed = 0.6f;

        static MarkerCamera current;
        static int shownAt;

        Camera player;
        Camera own;
        mainMenu menu;

        // Called for every marker shown in this frame.
        internal static void Show(Camera cam)
        {
            shownAt = Time.frameCount;
            if (current != null && current.player == cam) { return; }
            if (current != null) { Destroy(current.gameObject); }
            GameObject go = new GameObject(CameraName);
            go.transform.parent = cam.transform;
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            current = go.AddComponent(typeof(MarkerCamera)) as MarkerCamera;
            current.player = cam;
            current.menu = cam.GetComponent(typeof(mainMenu)) as mainMenu;
            current.own = go.AddComponent(typeof(Camera)) as Camera;
            current.own.clearFlags = CameraClearFlags.Depth;
            current.own.cullingMask = 1 << Layer;
            current.own.nearClipPlane = cam.nearClipPlane;
            current.own.farClipPlane = Far;
            current.own.enabled = false;
            Log(Level.Debug, "Markers: camera added");
        }

        void LateUpdate()
        {
            if (player == null || own == null) { return; }
            // One frame of grace: a marker may be placed after this ran. Not over the pause menu, whose
            // bright backdrop belongs to the player camera's picture, nor over closed eyes (sleeping, loading),
            // whose lids do too.
            bool show = player.enabled && Time.frameCount - shownAt <= 1 && !QolExtraButtons.GamePaused() && !EyesClosed();
            if (own.enabled != show) { own.enabled = show; }
            if (!show) { return; }
            player.cullingMask &= ~(1 << Layer);
            own.depth = player.depth + DepthStep;
            own.rect = player.rect;
            // The game's cameras hand the picture on in a texture of the deferred path (CopyToScreenRT);
            // what a camera of another path draws in between is lost under the next one, the camera
            // of the held items.
            own.renderingPath = player.renderingPath;
            own.hdr = player.hdr;
        }

        bool EyesClosed()
        {
            return menu != null && menu.topEyeLid != null && menu.topEyeLid.transform.localPosition.y < LidClosed;
        }

        // Runs after the player camera has rendered, so a view set only for its picture counts here too.
        void OnPreCull()
        {
            if (player != null && own != null) { own.fieldOfView = player.fieldOfView; }
        }
    }
}
