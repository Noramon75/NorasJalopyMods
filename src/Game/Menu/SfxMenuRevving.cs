using System.Collections;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Revving in the main menu (Graphics & Sound > Sounds): five seconds after the title screen
    // opens, the Laika's engine starts; then every 3 to 6 seconds it revs in one of a few rhythms
    // ("brum", "brum brum", "brum brum bruuum", "bruuuuuuuuum", each "u" about a second). A
    // rhythm starts only after the previous one has ended.
    //
    // Sound only: the mod plays the game's engine clips on an AudioSource of its own on the menu
    // car and raises its pitch for each rev, as the game does with the engine pitch while driving
    // (CarControleScript.EngineSound). The car's physics, controls, and engine state are not
    // touched, so it cannot move. The start is as in CarLogic.EngineTurnedOn: the start clip once,
    // the engine loop 0.94 s later.
    // Clips: the menu car's own (CarLogic.engineStartAudio, the installed engine's
    // EngineComponent.engineAudio and engineAudioPitch) where it has them, else the game's clips
    // by name among the loaded ones.
    public static class SfxMenuRevving
    {
        // From MenuStart.Attach (start of MainMenuBook.Start).
        internal static void Attach(MainMenuBook menu)
        {
            if (menu == null || !Settings.On(ModKeys.MenuRevving)) { return; }
            if (menu.GetComponent(typeof(MenuRevvingEngine)) != null) { return; }
            menu.gameObject.AddComponent(typeof(MenuRevvingEngine));
        }

        internal static void Report(Level level, string text)
        {
            Log(level, "Menu revving: " + text);
        }
    }

    // On the MainMenuBook object, so it ends with the title screen.
    public class MenuRevvingEngine : MonoBehaviour
    {
        const float StartDelay = 5f;
        // CarLogic.EngineTurnedOn waits this long between the start clip and the engine loop.
        const float StartToIdle = 0.94f;
        const float PauseMin = 3f;
        const float PauseMax = 6f;
        // One "u" of a rev.
        const float Unit = 1f;
        const float Rise = 0.15f;
        const float Fall = 0.35f;
        const float Gap = 0.2f;
        // Pitch at the top of a rev, as a multiple of the idle pitch; longer revs go higher.
        const float ShortPeak = 1.6f;
        const float LongPeak = 1.9f;
        const float IdleVolume = 0.8f;

        // The rhythms, as the length of each rev in units. The log names each rev by its length
        // (RevName), so "brum brum bruuum" is "short short long".

        static readonly int[][] Rhythms =
        {
            new[] { 1 },
            new[] { 1, 1 },
            new[] { 1, 1, 3 },
            new[] { 9 },
        };

        // One word per rev: 1 unit short, 2 med, 3 long, more very long.
        static string RevName(int units) => units <= 1 ? "short" : units == 2 ? "med" : units == 3 ? "long" : "very long";

        static string RhythmName(int[] revs)
        {
            var words = new string[revs.Length];
            for (int i = 0; i < revs.Length; i++) { words[i] = RevName(revs[i]); }
            return string.Join(" ", words);
        }

        static readonly string[] StartClips = { "Engine_Start", "EngineStart_01", "ignitionStart" };
        static readonly string[] IdleClips = { "Engine", "lowIdle", "medIdle" };

        AudioSource source;
        float idlePitch = 1f;
        int lastRhythm = -1;

        void Start()
        {
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            yield return new WaitForSeconds(StartDelay);
            AudioClip start, idle;
            if (!Setup(out start, out idle)) { yield break; }
            if (start != null) { source.PlayOneShot(start, 1f); }
            SfxMenuRevving.Report(Level.Trace, "engine start at " + Time.timeSinceLevelLoad.ToString("0.0") + " s");
            yield return new WaitForSeconds(start != null ? StartToIdle : 0f);
            source.clip = idle;
            source.loop = true;
            source.pitch = idlePitch;
            source.volume = IdleVolume;
            source.Play();
            while (true)
            {
                yield return new WaitForSeconds(Random.Range(PauseMin, PauseMax));
                int pick = Random.Range(0, Rhythms.Length);
                if (pick == lastRhythm) { pick = (pick + 1) % Rhythms.Length; }
                lastRhythm = pick;
                SfxMenuRevving.Report(Level.Trace, "revving \"" + RhythmName(Rhythms[pick]) + "\" at " + Time.timeSinceLevelLoad.ToString("0.0") + " s");
                int[] revs = Rhythms[pick];
                for (int i = 0; i < revs.Length; i++)
                {
                    if (i > 0) { yield return new WaitForSeconds(Gap); }
                    yield return StartCoroutine(Rev(revs[i]));
                }
            }
        }

        // One rev: up to the peak, held for the rest of its length, and back to idle.
        IEnumerator Rev(int units)
        {
            float peak = idlePitch * (units > 1 ? LongPeak : ShortPeak);
            float hold = Mathf.Max(0f, units * Unit - Rise);
            yield return StartCoroutine(Ramp(idlePitch, peak, IdleVolume, 1f, Rise));
            if (hold > 0f) { yield return new WaitForSeconds(hold); }
            yield return StartCoroutine(Ramp(peak, idlePitch, 1f, IdleVolume, Fall));
        }

        IEnumerator Ramp(float fromPitch, float toPitch, float fromVolume, float toVolume, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                source.pitch = Mathf.Lerp(fromPitch, toPitch, k);
                source.volume = Mathf.Lerp(fromVolume, toVolume, k);
                yield return null;
            }
            source.pitch = toPitch;
            source.volume = toVolume;
        }

        // The menu car and the clips; the AudioSource sits where the car's engine sound does and
        // copies its 3D settings.
        bool Setup(out AudioClip start, out AudioClip idle)
        {
            start = null;
            idle = null;
            CarLogic car = Object.FindObjectOfType(typeof(CarLogic)) as CarLogic;
            AudioSource engine = car == null || car.engineObject == null ? null : car.engineObject.GetComponent(typeof(AudioSource)) as AudioSource;
            CarPerformance performance = car == null ? null : car.GetComponent(typeof(CarPerformance)) as CarPerformance;
            EngineComponent installed = performance == null || performance.installedEngine == null ? null : performance.installedEngine.GetComponent(typeof(EngineComponent)) as EngineComponent;
            if (car != null) { start = car.engineStartAudio; }
            if (installed != null && installed.engineAudio != null)
            {
                idle = installed.engineAudio;
                if (installed.engineAudioPitch > 0f) { idlePitch = installed.engineAudioPitch; }
            }
            if (start == null) { start = ClipNamed(StartClips); }
            if (idle == null) { idle = ClipNamed(IdleClips); }
            if (idle == null)
            {
                SfxMenuRevving.Report(Level.Warn, "no engine sound found (car " + (car != null) + ")");
                return false;
            }
            GameObject holder = engine != null ? engine.gameObject : car != null ? car.gameObject : Camera.main != null ? Camera.main.gameObject : gameObject;
            source = holder.AddComponent(typeof(AudioSource)) as AudioSource;
            source.playOnAwake = false;
            if (engine != null)
            {
                source.minDistance = engine.minDistance;
                source.maxDistance = engine.maxDistance;
                source.rolloffMode = engine.rolloffMode;
                source.panLevel = engine.panLevel;
                source.dopplerLevel = engine.dopplerLevel;
            }
            SfxMenuRevving.Report(Level.Info, "engine started (car " + (car != null) + ", start " + (start == null ? "-" : start.name) + ", idle " + idle.name + ", pitch " + idlePitch.ToString("0.00") + ")");
            return true;
        }

        static AudioClip ClipNamed(string[] names)
        {
            Object[] loaded = Resources.FindObjectsOfTypeAll(typeof(AudioClip));
            foreach (string name in names)
            {
                foreach (Object o in loaded) { if (o.name == name) { return (AudioClip)o; } }
            }
            return null;
        }
    }
}
