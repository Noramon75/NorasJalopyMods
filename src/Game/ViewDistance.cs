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

        // Start of RouteGenerator.Start (the game scene).
        public static void Attach(RouteGenerator rg)
        {
            // World info starts here too: this prefix already exists, so it needs no patch site of
            // its own.
            InfoText.Attach();
            // Fixed time of day as well.
            TimeOfDay.Attach(rg);
            // And the Laika shop in Berlin.
            LaikaBerlin.Attach(rg);
            // And the Mini Laika on the rear-view mirror, which has no switch.
            MiniLaika.Attach(rg);
            // And Close map after route selection.
            MapAutoClose.Attach(rg);
            // And No tilt in mid-air.
            NoAirTilt.Attach();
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
            Messages.Show(ModKeys.ViewDistance, "Longer view distance: x" + Factor);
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

    // No dust clouds: SkiddingScript.Update starts the mud smoke of a wheel on dirt roads and the
    // grass smoke on grass with ParticleSystem.Play(); the patch calls Play here instead. Skid smoke
    // on tarmac, dirt on the car, grip, and sounds are left as they are.
    public static class Dust
    {
        static bool? on;

        public static void Play(ParticleSystem ps)
        {
            if (on == null) { on = Settings.On(ModKeys.NoDustClouds); }
            if (!on.Value) { ps.Play(); return; }
            Messages.Show(ModKeys.NoDustClouds, "No dust clouds: dust or grass smoke left out");
        }
    }
}
