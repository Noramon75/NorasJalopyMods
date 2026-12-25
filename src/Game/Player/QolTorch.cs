using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Torch (QoL > Player), docs/game/player.md: a cone of light from the player's view on foot,
    // switched with the key "Torch" of keys.ini. It costs nothing and never runs down. In the
    // driver's seat it is off, and stays off after getting out.
    public static class QolTorch
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.Torch);

        internal static bool On { get { return on.On; } }

        // Called from SceneStart.Attach, so no patch site of its own.
        public static void Attach(RouteGenerator rg)
        {
            if (!on.On || rg == null || rg.GetComponent(typeof(TorchLight)) != null) { return; }
            rg.gameObject.AddComponent(typeof(TorchLight));
        }
    }

    public class TorchLight : MonoBehaviour
    {
        // Game units, about 2.5 per metre: the light reaches about 20 m.
        const float Range = 50f;
        const float Angle = 55f;
        const float Intensity = 1.6f;
        // Held a little to the right of and below the eyes.
        static readonly Vector3 Hand = new Vector3(0.5f, -0.5f, 0f);
        static readonly Color Bulb = new Color(1f, 0.95f, 0.82f);

        Light torch;

        void Update()
        {
            bool lit = torch != null && torch.enabled;
            if (lit && QolExtraButtons.InDriverSeat()) { torch.enabled = false; return; }
            if (!QolExtraButtons.KeyDown("Torch")) { return; }
            Camera cam = Camera.main;
            if (cam == null) { return; }
            if (torch == null) { torch = Create(); }
            // The view may have changed its camera since the last time.
            torch.transform.parent = cam.transform;
            torch.transform.localPosition = Hand;
            torch.transform.localRotation = Quaternion.identity;
            torch.enabled = !lit;
            Log(Level.Debug, "torch " + (torch.enabled ? "on" : "off"));
        }

        static Light Create()
        {
            GameObject go = new GameObject("NorasJalopyMods.Torch");
            Light light = go.AddComponent(typeof(Light)) as Light;
            light.type = LightType.Spot;
            light.range = Range;
            light.spotAngle = Angle;
            light.intensity = Intensity;
            light.color = Bulb;
            light.shadows = LightShadows.None;
            // Otherwise the quality setting's number of pixel lights may drop it to a vertex light.
            light.renderMode = LightRenderMode.ForcePixel;
            light.enabled = false;
            return light;
        }
    }
}
