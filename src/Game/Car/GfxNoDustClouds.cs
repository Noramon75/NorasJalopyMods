using UnityEngine;

namespace NorasJalopyMods
{
    // No dust clouds: SkiddingScript.Update starts the mud smoke of a wheel on dirt roads and the
    // grass smoke on grass with ParticleSystem.Play(); the patch calls Play here instead. Skid smoke
    // on tarmac, dirt on the car, grip, and sounds are left as they are.
    public static class GfxNoDustClouds
    {
        static bool? on;

        public static void Play(ParticleSystem ps)
        {
            if (on == null) { on = Settings.On(ModKeys.NoDustClouds); }
            if (!on.Value) { ps.Play(); return; }
            Messages.Log(ModKeys.NoDustClouds, "No dust clouds: dust or grass smoke left out");
        }
    }
}
