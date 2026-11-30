using UnityEngine;

namespace NorasJalopyMods
{
    // Graphics mods: they change only what is drawn, never the game's mechanics.
    // Longer view distance: the player camera's far clip plane and the LOD bias are doubled, and the
    // fog is halved while the camera renders. The game sets the fog density in DNC_DayNight
    // (Assembly-CSharp-firstpass) and reads it back, so the density is changed only between
    // OnPreRender and OnPostRender and the game always sees its own value.
    public static class ViewDistance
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
                Settings.Log("view distance: lod bias " + QualitySettings.lodBias + ", far clip " + cam.farClipPlane + ", fog " + RenderSettings.fog + " density " + RenderSettings.fogDensity + " mode " + RenderSettings.fogMode);
                QualitySettings.lodBias *= Factor;
            }
            cam.farClipPlane *= Factor;
            cam.gameObject.AddComponent(typeof(ViewDistanceCamera));
            Messages.Log(ModKeys.ViewDistance, "Longer view distance: x" + Factor);
        }
    }

    // On the player camera: halves the fog density for the camera's own rendering only.
    public class ViewDistanceCamera : MonoBehaviour
    {
        float saved = -1f;

        void OnPreRender()
        {
            saved = RenderSettings.fogDensity;
            RenderSettings.fogDensity = saved / ViewDistance.Factor;
        }

        void OnPostRender()
        {
            if (saved >= 0f) { RenderSettings.fogDensity = saved; saved = -1f; }
        }
    }

    // No particles from the car (key NoDustClouds): the clouds the player's car makes are not drawn.
    // - Dust and grass: SkiddingScript.Update starts the mud smoke of a wheel on dirt roads and the
    //   grass smoke on grass with ParticleSystem.Play(); the patch calls Play here instead.
    // - Tyre smoke: the white clouds when a wheel skids (braking, spinning) come from the legacy
    //   emitters SkiddingScript.skidSmoke and skidWetSmoke (SmokeRL/RR, WaterSmokeRL/RR on
    //   FrameHolder), switched on and off by SkiddingScript.Update; their renderers are switched
    //   off once at the scene start.
    // - Exhaust: CarLogic.exhaust, set active when the engine starts; its renderers are switched off
    //   once, so the game's own switching stays as it is.
    // Dirt on the car, grip, skid marks, sounds, and the engine's damage smoke stay as they are.
    public static class Dust
    {
        static bool? on;

        public static void Play(ParticleSystem ps)
        {
            if (on == null) { on = Settings.On(ModKeys.NoDustClouds); }
            if (!on.Value) { ps.Play(); return; }
            Messages.Log(ModKeys.NoDustClouds, "No particles from the car: dust or grass smoke left out");
        }

        // From SceneStart.Attach (start of RouteGenerator.Start).
        internal static void Attach()
        {
            if (!Settings.On(ModKeys.NoDustClouds)) { return; }
            CarLogic car = Scene.LogicOf(Scene.CarObject());
            if (car == null) { Settings.Log("no particles from the car: no car found"); return; }
            Transform holder = car.transform.parent != null && car.transform.parent.parent != null ? car.transform.parent.parent : car.transform;
            int off = 0;
            foreach (Component c in holder.GetComponentsInChildren(typeof(SkiddingScript), true))
            {
                SkiddingScript skid = (SkiddingScript)c;
                off += Hide(skid.skidSmoke) + Hide(skid.skidWetSmoke);
            }
            off += Hide(car.exhaust);
            Messages.Log(ModKeys.NoDustClouds, "No particles from the car: " + off + " tyre smoke and exhaust renderers off");
        }

        static int Hide(GameObject go)
        {
            if (go == null) { return 0; }
            int n = 0;
            foreach (Component c in go.GetComponentsInChildren(typeof(Renderer), true))
            {
                ((Renderer)c).enabled = false;
                n++;
            }
            return n;
        }
    }
}
