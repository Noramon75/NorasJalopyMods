using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Graphics mods: they change only what is drawn, never the game's mechanics.
    // View distance doubled: the player camera's far clip plane and the LOD bias are doubled, and the
    // fog is halved while the camera renders. The game sets the fog density in DNC_DayNight
    // (Assembly-CSharp-firstpass) and reads it back, so the density is changed only between
    // OnPreRender and OnPostRender and the game always sees its own value.
    public static class GfxViewDistance
    {
        public const float Factor = 2f;
        static bool lodDone;

        // Called from SceneStart.Attach (start of RouteGenerator.Start, the game scene).
        internal static void Attach()
        {
            if (!Settings.On(ModKeys.ViewDistance)) { return; }
            Camera cam = Camera.main;
            if (cam == null || cam.GetComponent(typeof(ViewDistanceCamera)) != null) { return; }
            if (!lodDone)
            {
                lodDone = true;
                Log(Level.Info, "view distance: lod bias " + QualitySettings.lodBias + ", far clip " + cam.farClipPlane + ", fog " + RenderSettings.fog + " density " + RenderSettings.fogDensity + " mode " + RenderSettings.fogMode);
                QualitySettings.lodBias *= Factor;
            }
            cam.farClipPlane *= Factor;
            cam.gameObject.AddComponent(typeof(ViewDistanceCamera));
            Log(Level.Info, "View distance doubled: x" + Factor);
        }
    }

    // On the player camera: halves the fog density for the camera's own rendering only.
    public class ViewDistanceCamera : MonoBehaviour
    {
        float saved = -1f;

        void OnPreRender()
        {
            saved = RenderSettings.fogDensity;
            RenderSettings.fogDensity = saved / GfxViewDistance.Factor;
        }

        void OnPostRender()
        {
            if (saved >= 0f) { RenderSettings.fogDensity = saved; saved = -1f; }
        }
    }
}
