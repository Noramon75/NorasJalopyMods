using System.Reflection;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Fixed time of day: the game's clock (DNC_DayNight in Assembly-CSharp-firstpass, which the
    // patcher does not touch) stays at the hour chosen in the app. Sun, light, sky, fog, street
    // lights, and the clocks follow the held time; the game itself already stops its clock at 7:30
    // after waking and at 23:00, and the day counter of the save comes from sleeping.
    public static class GfxFixedTime
    {
        // The chosen hour, or -1 when the mod is off ("game").
        public static int Hour()
        {
            string value = Settings.Value(ModKeys.FixedTime);
            int hour;
            return int.TryParse(value, out hour) && hour >= 0 && hour <= 23 ? hour : -1;
        }

        // Called from SceneStart.Attach (start of RouteGenerator.Start, the game scene), so the
        // mod needs no patch site of its own.
        public static void Attach(RouteGenerator rg)
        {
            int hour = Hour();
            if (hour < 0 || rg == null || rg.uDayCycle == null) { return; }
            DNC_DayNight cycle = rg.uDayCycle.GetComponent(typeof(DNC_DayNight)) as DNC_DayNight;
            if (cycle == null || cycle.GetComponent(typeof(FixedTimeDriver)) != null) { return; }
            FixedTimeDriver driver = cycle.gameObject.AddComponent(typeof(FixedTimeDriver)) as FixedTimeDriver;
            driver.Hour = hour;
            Log(Level.Info, "fixed time: attached at " + hour + ":00");
            Log(Level.Info, "Fixed time of day: " + hour + ":00");
        }
    }

    // On the DNC_DayNight object. Holds the clock every frame and sets the light of the held hour
    // whenever the active set of lighting transitions changes (the weather enables the sun, heavy
    // rain, or fog and light rain set when a drive starts) and once after the start.
    public class FixedTimeDriver : MonoBehaviour
    {
        public int Hour;
        DNC_DayNight cycle;
        int appliedMask = -1;
        static FieldInfo currentTransition, sourceState;
        static MethodInfo applyCurrent;

        void Start()
        {
            cycle = GetComponent(typeof(DNC_DayNight)) as DNC_DayNight;
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            if (currentTransition == null)
            {
                currentTransition = typeof(DNC_DayNight).GetField("_currentTransition", flags);
                sourceState = typeof(DNC_DayNight).GetField("_sourceEnvironmentState", flags);
                applyCurrent = typeof(DNC_DayNight).GetMethod("ApplyCurrentTransition", flags);
            }
            if (currentTransition == null || sourceState == null || applyCurrent == null)
            {
                Log(Level.Warn, "fixed time: DNC_DayNight members not found; only the clock is held");
            }
        }

        // Both before and after the game's own Update (their order is not fixed), so every reader
        // in the frame sees the held hour.
        void Update() { Hold(); }

        void LateUpdate()
        {
            if (cycle == null) { return; }
            Hold();
            // While the game pauses its clock (7:30 after waking, 23:00) DNC_DayNight.Update returns
            // before it turns the sun; the sun is set here the same way.
            cycle.transform.rotation = Quaternion.Euler(0f, 0f, 0.004166667f * cycle._timeInSeconds);
            if (cycle.attachedTo != null) { cycle.transform.position = cycle.attachedTo.position; }
            int mask = EnabledMask();
            if (mask != appliedMask)
            {
                appliedMask = mask;
                ApplyLight();
            }
        }

        void Hold()
        {
            if (cycle == null) { return; }
            cycle._timeInSeconds = Hour * 3600f;
            cycle.timeInHours = Hour;
        }

        int EnabledMask()
        {
            TimeOfDayTransition[] all = cycle.timeOfDayTransitions;
            int mask = 0;
            for (int i = 0; all != null && i < all.Length && i < 31; i++)
            {
                if (all[i] != null && all[i].enabled) { mask |= 1 << i; }
            }
            return mask;
        }

        // The light of the held hour: the last enabled transition that started before it, blended
        // from the one before if the hour lies inside its window. The game's own blend
        // (ApplyCurrentTransition) does the work, with the transition and its source set here;
        // with the clock held it then keeps the same light every frame.
        void ApplyLight()
        {
            if (currentTransition == null || sourceState == null || applyCurrent == null) { return; }
            TimeOfDayTransition[] all = cycle.timeOfDayTransitions;
            TimeOfDayTransition last = null, before = null;
            float lastAgo = float.MaxValue, beforeAgo = float.MaxValue;
            for (int i = 0; all != null && i < all.Length; i++)
            {
                TimeOfDayTransition t = all[i];
                if (t == null || !t.enabled) { continue; }
                float ago = Hour - t.startHour;
                if (ago < 0f) { ago += 24f; }
                if (ago < lastAgo) { before = last; beforeAgo = lastAgo; last = t; lastAgo = ago; }
                else if (ago < beforeAgo) { before = t; beforeAgo = ago; }
            }
            if (last == null) { return; }
            if (before == null) { before = last; }
            currentTransition.SetValue(cycle, last);
            sourceState.SetValue(cycle, StateOf(before));
            applyCurrent.Invoke(cycle, null);
            Log(Level.Info, "fixed time: light of " + Hour + ":00 from " + last.name + " (started " + last.startHour + "h, " + last.durationInHours + "h long), before " + before.name);
        }

        static EnvironmentState StateOf(TimeOfDayTransition t)
        {
            EnvironmentState s = new EnvironmentState();
            s.ambientLight = t.ambientLight;
            s.moonTintColor = t.moonTintColor;
            s.sunColor = t.sunColor;
            s.sunIntensity = t.sunIntensity;
            s.sunTintColor = t.sunTintColor;
            s.fogColor = t.fogColor;
            s.fogDensity = t.fogDensity;
            s.skyboxBlendValue = t.skyboxBlendValue;
            s.skyboxTintColor = t.skyboxTintColor;
            s.auxColor1 = t.auxColor1;
            s.auxColor2 = t.auxColor2;
            return s;
        }
    }
}
