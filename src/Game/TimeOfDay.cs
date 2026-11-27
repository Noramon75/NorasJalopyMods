using System;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace NorasJalopyMods
{
    // Called at the start of RouteGenerator.Start (the game scene). For the planned "Time of day"
    // mod: with mod messages on, it writes the day-night transitions of DNC_DayNight (scene data,
    // not readable from the DLLs) to output_log.txt, once per game session.
    public static class TimeOfDay
    {
        static bool logged;

        public static void Attach(RouteGenerator rg)
        {
            if (logged || !Settings.On(ModKeys.DebugMessages)) { return; }
            logged = true;
            try { LogTransitions(); }
            catch (Exception e) { Settings.Log("day-night transitions not readable: " + e.Message); }
        }

        static void LogTransitions()
        {
            UnityEngine.Object dn = UnityEngine.Object.FindObjectOfType(typeof(DNC_DayNight));
            if (dn == null) { Settings.Log("day-night: no DNC_DayNight in the scene"); return; }
            FieldInfo field = dn.GetType().GetField("timeOfDayTransitions", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            Array transitions = field == null ? null : field.GetValue(dn) as Array;
            if (transitions == null) { Settings.Log("day-night: no transitions"); return; }
            for (int i = 0; i < transitions.Length; i++)
            {
                object t = transitions.GetValue(i);
                var sb = new StringBuilder("day-night transition " + i + ":");
                if (t != null)
                {
                    foreach (FieldInfo f in t.GetType().GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
                    {
                        object v = f.GetValue(t);
                        if (v is UnityEngine.Object) { v = ((UnityEngine.Object)v).name; }
                        sb.Append(' ').Append(f.Name).Append('=').Append(v);
                    }
                }
                Settings.Log(sb.ToString());
            }
        }
    }
}
