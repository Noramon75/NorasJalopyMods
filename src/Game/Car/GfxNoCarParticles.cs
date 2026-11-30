using UnityEngine;

namespace NorasJalopyMods
{
    // No particles from the car (key NoCarParticles): the clouds the player's car makes are not drawn.
    // - Dust and grass: SkiddingScript.Update starts the mud smoke of a wheel on dirt roads and the
    //   grass smoke on grass with ParticleSystem.Play(); the patch calls Play here instead.
    // - Tyre smoke: the white clouds when a wheel skids (braking, spinning) come from the legacy
    //   emitters SkiddingScript.skidSmoke and skidWetSmoke (SmokeRL/RR, WaterSmokeRL/RR on
    //   FrameHolder), switched on and off by SkiddingScript.Update; their renderers are switched
    //   off once at the scene start.
    // - Exhaust: CarLogic.exhaust, set active when the engine starts; its renderers are switched off
    //   once, so the game's own switching stays as it is.
    // Dirt on the car, grip, skid marks, sounds, and the engine's damage smoke stay as they are.
    public static class GfxNoCarParticles
    {
        static bool? on;

        public static void Play(ParticleSystem ps)
        {
            if (on == null) { on = Settings.On(ModKeys.NoCarParticles); }
            if (!on.Value) { ps.Play(); return; }
            Messages.Log(ModKeys.NoCarParticles, "No particles from the car: dust or grass smoke left out");
        }

        // From SceneStart.Attach (start of RouteGenerator.Start).
        internal static void Attach()
        {
            if (!Settings.On(ModKeys.NoCarParticles)) { return; }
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
            Messages.Log(ModKeys.NoCarParticles, "No particles from the car: " + off + " tyre smoke and exhaust renderers off");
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
