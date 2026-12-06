using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace NorasJalopyMods
{
    // bench [seconds]: the game's frame rate over the given time, on whatever machine the game runs
    // on: frames, average frame rate, average, median, 95th percentile and slowest frame time, the
    // "1 % low" (the frame rate of the slowest 1 % of the frames), the frames over 50 and 100 ms,
    // and when the ten slowest came. perf is the same command.
    // bench mods <seconds> [key[=value] | minilaika] ...: each named mod measured on and off in
    // turn, the rest unchanged, then every mod's earlier value restored; one line per mod with the
    // difference. Only mods that apply at once can be switched in a running scene; "minilaika"
    // hides and shows the Mini Laika (it follows the mods but is no switch of its own).
    //
    // A measurement starts once the console is closed (the open console stops the game's time
    // and draws itself) and after a settle time, and uses the real clock. Results go to the log,
    // dev-output.txt, and for half a minute to the screen (upper centre), so they can be read with
    // the console closed and over a Steam Remote Play stream.
    internal static class DevBench
    {
        const float DefaultSeconds = 10f;
        // After the console closes and after each switch: loading, first-frame work, and the
        // switch's own one-time cost stay out of the numbers.
        const float SettleSeconds = 2f;
        const float NoteSeconds = 30f;
        const string MiniLaika = "minilaika";
        // Measured when "bench mods" names none: the suspects that can be switched in a running scene.
        static readonly string[] DefaultMods = { MiniLaika, ModKeys.CameraHud };
        static bool running;

        sealed class Result
        {
            public int Frames, Over50, Over100;
            public float Seconds, Fps, AverageMs, MedianMs, P95Ms, MaxMs, LowFps;
            public readonly List<KeyValuePair<float, float>> Slowest = new List<KeyValuePair<float, float>>();
        }

        internal static string Run(string[] a)
        {
            if (DevConsole.Instance == null) { return "no console object"; }
            if (running) { return "bench: a measurement is running"; }
            if (a.Length > 1 && a[1].ToLowerInvariant() == "mods") { return Mods(a); }
            float seconds;
            if (!TrySeconds(a.Length > 1 ? a[1] : null, out seconds)) { return DevHelp.Usage("perf bench"); }
            running = true;
            DevConsole.Instance.StartCoroutine(Single(seconds));
            return "bench: " + Num(seconds) + " s, starting " + Num(SettleSeconds) + " s after the console is closed";
        }

        static string Mods(string[] a)
        {
            float seconds;
            if (!TrySeconds(a.Length > 2 ? a[2] : null, out seconds)) { return DevHelp.Usage("perf bench"); }
            var names = new List<string>();
            for (int i = 3; i < a.Length; i++) { names.Add(a[i]); }
            if (names.Count == 0) { names.AddRange(DefaultMods); }
            var items = new List<string>();
            foreach (string name in names)
            {
                if (name.ToLowerInvariant() == MiniLaika) { items.Add(MiniLaika); continue; }
                string key = name.Split('=')[0];
                ModInfo mod = ModCatalog.Current.Find(key);
                if (mod == null) { return "bench: unknown mod " + key; }
                if (mod.Applies != ModApplies.Now) { return "bench: " + mod.Key + " applies only at the next scene; compare two game starts instead"; }
                items.Add(name);
            }
            running = true;
            DevConsole.Instance.StartCoroutine(Compare(seconds, items));
            float total = items.Count * 2 * (seconds + SettleSeconds) + SettleSeconds;
            return "bench mods: " + string.Join(", ", items.ToArray()) + ", " + Num(seconds) + " s each way, about " + Num(total) + " s in all after the console is closed";
        }

        static IEnumerator Single(float seconds)
        {
            try
            {
                yield return DevConsole.Instance.StartCoroutine(Ready());
                var r = new Result();
                yield return DevConsole.Instance.StartCoroutine(Measure(seconds, r));
                string text = "bench: " + Line(r);
                var sb = new StringBuilder(text).Append("; slowest at");
                foreach (var s in r.Slowest) { sb.Append(' ').Append(Num(s.Key)).Append("s/").Append(s.Value.ToString("0", CultureInfo.InvariantCulture)).Append("ms"); }
                DevConsole.Instance.Report(sb.ToString());
                Show(text);
            }
            finally { running = false; }
        }

        static IEnumerator Compare(float seconds, List<string> items)
        {
            var before = new Dictionary<ModInfo, string>();
            foreach (ModInfo m in ModCatalog.Current.Mods) { before[m] = DevSettings.Current(m); }
            var lines = new List<string>();
            try
            {
                yield return DevConsole.Instance.StartCoroutine(Ready());
                foreach (string item in items)
                {
                    var on = new Result();
                    var off = new Result();
                    string problem = null;
                    if (item == MiniLaika)
                    {
                        GameObject laika = GameObject.Find(AutoMiniLaika.ObjectName);
                        if (laika == null) { lines.Add("bench minilaika: no Mini Laika in this scene"); continue; }
                        yield return DevConsole.Instance.StartCoroutine(Measure(seconds, on));
                        laika.SetActive(false);
                        yield return DevConsole.Instance.StartCoroutine(Settle());
                        yield return DevConsole.Instance.StartCoroutine(Measure(seconds, off));
                        if (laika != null) { laika.SetActive(true); }
                    }
                    else
                    {
                        int eq = item.IndexOf('=');
                        ModInfo mod = ModCatalog.Current.Find(eq < 0 ? item : item.Substring(0, eq));
                        // "1", or the named value (a three-way switch's other setting); off is the game's "0".
                        string onValue = eq >= 0 ? item.Substring(eq + 1) : "1";
                        const string offValue = "0";
                        problem = Settings.Apply(mod.Key, onValue);
                        if (problem == null)
                        {
                            yield return DevConsole.Instance.StartCoroutine(Settle());
                            yield return DevConsole.Instance.StartCoroutine(Measure(seconds, on));
                            problem = Settings.Apply(mod.Key, offValue);
                        }
                        if (problem == null)
                        {
                            yield return DevConsole.Instance.StartCoroutine(Settle());
                            yield return DevConsole.Instance.StartCoroutine(Measure(seconds, off));
                        }
                        string restored = Restore(before);
                        if (restored != null) { lines.Add("bench: not restored: " + restored); }
                        if (problem != null) { lines.Add("bench " + item + ": refused: " + problem); continue; }
                        yield return DevConsole.Instance.StartCoroutine(Settle());
                    }
                    lines.Add("bench " + item + ": on " + Short(on) + " | off " + Short(off) + " | on vs off " + Cost(on, off));
                }
            }
            finally
            {
                // Also when a measurement fails with an exception: no mod stays switched.
                string restored = Restore(before);
                if (restored != null) { lines.Add("bench: not restored: " + restored); }
                running = false;
                if (DevConsole.Instance != null)
                {
                    DevConsole.Instance.Report(lines.Count > 0 ? string.Join("\n", lines.ToArray()) : "bench mods: nothing measured");
                    foreach (string l in lines) { Show(l); }
                }
            }
        }

        // Every mod back to its value from before, in up to three passes: switching one can be
        // refused while another one it depends on or is blocked by still has the other value.
        // Returns the keys that could not be restored, or null.
        static string Restore(Dictionary<ModInfo, string> before)
        {
            var failed = new List<string>();
            for (int pass = 0; pass < 3; pass++)
            {
                failed.Clear();
                foreach (var kv in before)
                {
                    if (DevSettings.Current(kv.Key) == kv.Value) { continue; }
                    if (Settings.Apply(kv.Key.Key, kv.Value) != null) { failed.Add(kv.Key.Key); }
                }
                if (failed.Count == 0) { return null; }
            }
            return string.Join(",", failed.ToArray());
        }

        // Until the console is closed, then the settle time.
        static IEnumerator Ready()
        {
            while (DevConsole.Instance != null && DevConsole.Instance.IsOpen) { yield return null; }
            yield return DevConsole.Instance.StartCoroutine(Settle());
        }

        static IEnumerator Settle()
        {
            float end = Time.realtimeSinceStartup + SettleSeconds;
            while (Time.realtimeSinceStartup < end) { yield return null; }
        }

        static IEnumerator Measure(float seconds, Result r)
        {
            var times = new List<float>();
            var at = new List<float>();
            yield return null;
            float start = Time.realtimeSinceStartup;
            float last = start;
            while (Time.realtimeSinceStartup - start < seconds)
            {
                yield return null;
                float now = Time.realtimeSinceStartup;
                times.Add((now - last) * 1000f);
                at.Add(now - start);
                last = now;
            }
            Fill(r, times, at);
        }

        static void Fill(Result r, List<float> times, List<float> at)
        {
            r.Frames = times.Count;
            if (times.Count == 0) { return; }
            var sorted = new List<float>(times);
            sorted.Sort();
            float total = 0f;
            foreach (float t in times) { total += t; if (t > 50f) { r.Over50++; } if (t > 100f) { r.Over100++; } }
            r.Seconds = total / 1000f;
            r.Fps = times.Count / r.Seconds;
            r.AverageMs = total / times.Count;
            r.MedianMs = sorted[sorted.Count / 2];
            r.P95Ms = sorted[Math.Min(sorted.Count - 1, (int)(sorted.Count * 0.95f))];
            r.MaxMs = sorted[sorted.Count - 1];
            int worst = Math.Max(1, sorted.Count / 100);
            float worstTotal = 0f;
            for (int i = sorted.Count - worst; i < sorted.Count; i++) { worstTotal += sorted[i]; }
            r.LowFps = 1000f / (worstTotal / worst);
            var order = new List<int>();
            for (int i = 0; i < times.Count; i++) { order.Add(i); }
            order.Sort((x, y) => times[y].CompareTo(times[x]));
            for (int i = 0; i < Math.Min(10, order.Count); i++) { r.Slowest.Add(new KeyValuePair<float, float>(at[order[i]], times[order[i]])); }
        }

        static string Line(Result r)
        {
            if (r.Frames == 0) { return "no frames"; }
            return string.Format(CultureInfo.InvariantCulture,
                "{0} frames in {1:0.0} s, {2:0.0} fps (1 % low {3:0.0} fps), frame time average {4:0.0} ms, median {5:0.0} ms, p95 {6:0.0} ms, max {7:0.0} ms, over 50 ms {8}, over 100 ms {9}",
                r.Frames, r.Seconds, r.Fps, r.LowFps, r.AverageMs, r.MedianMs, r.P95Ms, r.MaxMs, r.Over50, r.Over100);
        }

        static string Short(Result r)
        {
            if (r.Frames == 0) { return "no frames"; }
            return string.Format(CultureInfo.InvariantCulture, "{0:0.0} fps (1 % low {1:0.0}, p95 {2:0.0} ms, over 50 ms {3})", r.Fps, r.LowFps, r.P95Ms, r.Over50);
        }

        // The difference the mod makes: frame rate (negative: the mod costs frames) and time per frame.
        static string Cost(Result on, Result off)
        {
            if (on.Frames == 0 || off.Frames == 0) { return "n/a"; }
            return string.Format(CultureInfo.InvariantCulture, "{0:+0.0;-0.0;0.0} fps ({1:+0.0;-0.0;0.0} %), {2:+0.00;-0.00;0.00} ms per frame",
                on.Fps - off.Fps, (on.Fps - off.Fps) / off.Fps * 100f, on.AverageMs - off.AverageMs);
        }

        static void Show(string text)
        {
            MessageOverlay.AddNote(text, Time.realtimeSinceStartup, NoteSeconds);
        }

        static bool TrySeconds(string text, out float seconds)
        {
            seconds = DefaultSeconds;
            if (text == null) { return true; }
            return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out seconds) && seconds > 0f && seconds <= 600f;
        }

        static string Num(float v) { return v.ToString("0.#", CultureInfo.InvariantCulture); }
    }
}
