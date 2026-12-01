using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace NorasJalopyMods
{
    // Debug overlay at the top right, switched with F9 (also in the main menu): versions, frame
    // rate, memory, and the system, refreshed every 0.1 s (the object count every 2 s, it searches
    // the scene). On the console's object, so it lives for the whole game session.
    //
    // What Unity 4.5 offers: Profiler.GetMonoUsedSize / GetMonoHeapSize (the managed heap) and
    // GetTotalAllocatedMemory / GetTotalReservedMemory (Unity's own allocations; 0 in a player
    // without profiler support, then shown as n/a), System.GC, and SystemInfo with the graphics
    // card's total memory; how much video memory is in use this Unity version cannot tell. The
    // process counters come from Windows (kernel32 K32GetProcessMemoryInfo, GlobalMemoryStatusEx):
    // Mono's System.Diagnostics.Process reports 0 there. The used address space matters for the
    // code-distance crash in docs/game/menu.md.
    public class DevStats : MonoBehaviour
    {
        const float Refresh = 0.1f;
        const float ObjectRefresh = 2f;
        const float MinWidth = 300f;
        const float FontScale = 1.5f;
        const float Margin = 8f;
        const double MB = 1024.0 * 1024.0;

        bool shown;
        string text = "";
        float nextRefresh;
        float nextObjects;
        int objects = -1;
        string versions;
        string system;
        GUIStyle style;
        string measured;
        float width = MinWidth;
        readonly Queue<float> frames = new Queue<float>();
        float lastFrame = -1f;

        // Set by the autostart word "stats": shown from the first frame on.
        internal static bool ShowAtStart;

        void Start()
        {
            if (ShowAtStart && !shown) { Toggle(); }
        }

        // Also the console command "stats".
        internal bool Toggle()
        {
            shown = !shown;
            nextRefresh = 0f;
            return shown;
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F9)) { Toggle(); }
            // Frame times in real time (the console pauses the game with timeScale 0).
            float now = Time.realtimeSinceStartup;
            if (lastFrame >= 0f) { frames.Enqueue(now - lastFrame); }
            lastFrame = now;
            while (frames.Count > 0 && Sum() > 1f) { frames.Dequeue(); }
            if (!shown || now < nextRefresh) { return; }
            nextRefresh = now + Refresh;
            try { text = Build(now); }
            catch (Exception e) { text = "stats failed: " + e.Message; }
        }

        // "player x y z h<heading> c<camera pitch>[ seated] | car x y z h<heading>"
        static string PlaceLine()
        {
            var sb = new StringBuilder();
            RigidbodyController player = null;
            Player.Controller(ref player);
            if (player != null)
            {
                Transform p = player.transform;
                sb.Append("player ").Append(DevCommands.At(p.position)).Append(" h").Append(p.eulerAngles.y.ToString("0", CultureInfo.InvariantCulture));
                if (Camera.main != null) { sb.Append(" c").Append(Camera.main.transform.eulerAngles.x.ToString("0", CultureInfo.InvariantCulture)); }
                if (player.driving || Player.IsSat(player.seatObj)) { sb.Append(" seated"); }
            }
            CarLogic car = Scene.LogicOf(Scene.CarObject());
            Rigidbody body = car == null ? null : Scene.Body(car.transform);
            if (body != null) { sb.Append(sb.Length > 0 ? " | " : "").Append("car ").Append(DevCommands.At(body.position)).Append(" h").Append(body.rotation.eulerAngles.y.ToString("0", CultureInfo.InvariantCulture)); }
            return sb.ToString();
        }

        float Sum()
        {
            float total = 0f;
            foreach (float f in frames) { total += f; }
            return total;
        }

        // Sections with one value per line (short lines), in the order of a check: what runs, how
        // fast, how much memory, on what screen, on what machine, then where and in which scene.
        string Build(float now)
        {
            if (versions == null) { versions = Versions(); }
            if (system == null) { system = SystemLines(); }
            var sb = new StringBuilder(versions);

            float total = 0f, max = 0f;
            foreach (float f in frames) { total += f; if (f > max) { max = f; } }
            int count = frames.Count;
            Section(sb, "Performance");
            Line(sb, "FPS", count > 0 && total > 0f ? (count / total).ToString("0.0", CultureInfo.InvariantCulture) : "-");
            Line(sb, "Frame", count > 0 ? (total / count * 1000f).ToString("0.0", CultureInfo.InvariantCulture) + " ms" : "-");
            Line(sb, "Slowest", (max * 1000f).ToString("0.0", CultureInfo.InvariantCulture) + " ms (last second)");

            Section(sb, "Memory");
            uint monoUsed = Profiler.GetMonoUsedSize();
            Line(sb, "Mono heap", monoUsed > 0 ? Size(monoUsed) + " of " + Size(Profiler.GetMonoHeapSize()) : Size(GC.GetTotalMemory(false)));
            Line(sb, "GC runs", GC.CollectionCount(0).ToString(CultureInfo.InvariantCulture));
            uint allocated = Profiler.GetTotalAllocatedMemory();
            Line(sb, "Unity", allocated > 0 ? Size(allocated) + " of " + Size(Profiler.GetTotalReservedMemory()) + " reserved" : "n/a in this player");
            ProcessLines(sb);

            Section(sb, "Display");
            Line(sb, "Screen", Screen.width + " x " + Screen.height);
            Line(sb, "Quality", QualityName());
            Line(sb, "vSync", QualitySettings.vSyncCount.ToString(CultureInfo.InvariantCulture));
            sb.Append(system);

            // Where the player is comes last: it changes most and is absent in the main menu.
            var places = new List<KeyValuePair<string, string>>();
            foreach (string place in PlaceLine().Split('|'))
            {
                string p = place.Trim();
                if (p.Length > 0) { places.Add(new KeyValuePair<string, string>(p.StartsWith("car") ? "Car" : "Player", p.Substring(p.IndexOf(' ') + 1))); }
            }
            OptionalSection(sb, "Places", places);

            if (now >= nextObjects)
            {
                nextObjects = now + ObjectRefresh;
                objects = FindObjectsOfType(typeof(GameObject)).Length;
            }
            var scene = new List<KeyValuePair<string, string>>();
            if (!string.IsNullOrEmpty(Application.loadedLevelName))
            {
                scene.Add(new KeyValuePair<string, string>("Name", Application.loadedLevelName));
                scene.Add(new KeyValuePair<string, string>("Objects", objects.ToString(CultureInfo.InvariantCulture)));
                scene.Add(new KeyValuePair<string, string>("Time scale", Time.timeScale.ToString("0.##", CultureInfo.InvariantCulture)));
            }
            OptionalSection(sb, "Scene", scene);
            return sb.ToString();
        }

        static void Section(StringBuilder sb, string name)
        {
            if (sb.Length > 0) { sb.Append('\n'); }
            sb.Append("<b>").Append(name).Append("</b>");
        }

        // A section with its lines, left out when it has none.
        static void OptionalSection(StringBuilder sb, string name, List<KeyValuePair<string, string>> lines)
        {
            if (lines.Count == 0) { return; }
            Section(sb, name);
            foreach (var line in lines) { Line(sb, line.Key, line.Value); }
        }

        static void Line(StringBuilder sb, string label, string value)
        {
            sb.Append("\n    ").Append(label).Append(": ").Append(value);
        }

        [StructLayout(LayoutKind.Sequential)]
        struct ProcessMemoryCounters
        {
            public uint cb;
            public uint PageFaultCount;
            public UIntPtr PeakWorkingSetSize;
            public UIntPtr WorkingSetSize;
            public UIntPtr QuotaPeakPagedPoolUsage;
            public UIntPtr QuotaPagedPoolUsage;
            public UIntPtr QuotaPeakNonPagedPoolUsage;
            public UIntPtr QuotaNonPagedPoolUsage;
            public UIntPtr PagefileUsage;
            public UIntPtr PeakPagefileUsage;
            public UIntPtr PrivateUsage;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct MemoryStatus
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        [DllImport("kernel32.dll")]
        static extern IntPtr GetCurrentProcess();

        [DllImport("kernel32.dll", EntryPoint = "K32GetProcessMemoryInfo")]
        static extern bool GetProcessMemoryInfo(IntPtr process, out ProcessMemoryCounters counters, uint size);

        [DllImport("kernel32.dll")]
        static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);

        static void ProcessLines(StringBuilder sb)
        {
            try
            {
                ProcessMemoryCounters c;
                uint size = (uint)Marshal.SizeOf(typeof(ProcessMemoryCounters));
                if (GetProcessMemoryInfo(GetCurrentProcess(), out c, size))
                {
                    Line(sb, "Working set", Size(c.WorkingSetSize.ToUInt64()) + " (peak " + Size(c.PeakWorkingSetSize.ToUInt64()) + ")");
                    Line(sb, "Private", Size(c.PrivateUsage.ToUInt64()));
                }
                MemoryStatus m = new MemoryStatus();
                m.dwLength = (uint)Marshal.SizeOf(typeof(MemoryStatus));
                if (GlobalMemoryStatusEx(ref m))
                {
                    Line(sb, "Address space", Size(m.ullTotalVirtual - m.ullAvailVirtual) + " used");
                    Line(sb, "RAM in use", m.dwMemoryLoad + " % of the system");
                }
            }
            catch (Exception e) { Line(sb, "Process", "n/a (" + e.GetType().Name + ")"); }
        }

        // The game version is 1.0: the app patches no other (hash check).
        static string Versions()
        {
            Assembly own = typeof(DevStats).Assembly;
            string product = Attribute<AssemblyInformationalVersionAttribute>(own) == null ? null : Attribute<AssemblyInformationalVersionAttribute>(own).InformationalVersion;
            string file = Attribute<AssemblyFileVersionAttribute>(own) == null ? null : Attribute<AssemblyFileVersionAttribute>(own).Version;
            string comment = Attribute<AssemblyDescriptionAttribute>(own) == null ? null : Attribute<AssemblyDescriptionAttribute>(own).Description;
            var sb = new StringBuilder();
            Section(sb, "Versions");
            Line(sb, "Jalopy", "1.0 (Unity " + Application.unityVersion + ")");
            Line(sb, "Mods", VersionText.OfFile(product, file, comment));
            return sb.ToString();
        }

        static T Attribute<T>(Assembly assembly) where T : Attribute
        {
            object[] found = assembly.GetCustomAttributes(typeof(T), false);
            return found.Length > 0 ? (T)found[0] : null;
        }

        static string SystemLines()
        {
            var sb = new StringBuilder();
            Section(sb, "System");
            Line(sb, "OS", OsName());
            Line(sb, "CPU", SystemInfo.processorType.Trim() + ", " + SystemInfo.processorCount + " threads");
            Line(sb, "RAM", Size(SystemInfo.systemMemorySize * MB));
            Line(sb, "GPU", SystemInfo.graphicsDeviceName);
            Line(sb, "VRAM", Size(SystemInfo.graphicsMemorySize * MB) + " (use not readable)");
            // "Direct3D 9.0c [nvldumdx.dll 32.0.16.1714]": the interface, then the driver in brackets.
            string api = SystemInfo.graphicsDeviceVersion;
            int bracket = api.IndexOf('[');
            Line(sb, "Graphics API", bracket > 0 ? api.Substring(0, bracket).Trim() : api);
            if (bracket > 0) { Line(sb, "Driver", api.Substring(bracket + 1).TrimEnd(']').Trim()); }
            Line(sb, "Shader level", SystemInfo.graphicsShaderLevel.ToString(CultureInfo.InvariantCulture));
            return "\n" + sb.ToString();
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct OsVersionInfo
        {
            public uint dwOSVersionInfoSize;
            public uint dwMajorVersion;
            public uint dwMinorVersion;
            public uint dwBuildNumber;
            public uint dwPlatformId;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string szCSDVersion;
        }

        [DllImport("ntdll.dll")]
        static extern int RtlGetVersion(ref OsVersionInfo info);

        // Windows gives a program without a Windows 10 manifest, such as Jalopy, the version 6.3
        // (Windows 8.1), so SystemInfo.operatingSystem reads "Windows 8.1 (6.3.19045)" on Windows 10.
        // RtlGetVersion tells the real one; Windows 11 still reports 10.0, with builds from 22000.
        static string OsName()
        {
            try
            {
                OsVersionInfo v = new OsVersionInfo();
                v.dwOSVersionInfoSize = (uint)Marshal.SizeOf(typeof(OsVersionInfo));
                if (RtlGetVersion(ref v) == 0)
                {
                    string name = v.dwMajorVersion == 10 ? (v.dwBuildNumber >= 22000 ? "Windows 11" : "Windows 10") : "Windows " + v.dwMajorVersion + "." + v.dwMinorVersion;
                    return name + ", build " + v.dwBuildNumber + " (" + (IntPtr.Size == 8 ? "64" : "32") + "-bit game)";
                }
            }
            catch (Exception) { }
            return SystemInfo.operatingSystem;
        }

        static string QualityName()
        {
            int level = QualitySettings.GetQualityLevel();
            string[] names = QualitySettings.names;
            return level >= 0 && level < names.Length ? names[level] : level.ToString(CultureInfo.InvariantCulture);
        }

        // MB below a GB, else GB.
        static string Size(double bytes)
        {
            double mb = bytes / MB;
            return mb < 1024.0 ? mb.ToString("0.0", CultureInfo.InvariantCulture) + " MB" : (mb / 1024.0).ToString("0.00", CultureInfo.InvariantCulture) + " GB";
        }

        void OnGUI()
        {
            if (!shown) { return; }
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label);
                style.alignment = TextAnchor.UpperLeft;
                style.wordWrap = false;
                style.normal.textColor = Color.white;
                style.richText = true;
                // 50 % larger than the skin's label; its size 0 means the font's own, 12 for the
                // default skin (Unity 4.5 cannot read a font's size).
                int baseSize = style.fontSize > 0 ? style.fontSize : 12;
                style.fontSize = Mathf.RoundToInt(baseSize * FontScale);
            }
            // As wide as the longest line, measured again when the text changes.
            if (!ReferenceEquals(measured, text))
            {
                measured = text;
                float widest = MinWidth;
                foreach (string line in text.Split('\n')) { widest = Mathf.Max(widest, style.CalcSize(new GUIContent(line)).x); }
                width = widest + 2f * Margin;
            }
            float height = style.CalcHeight(new GUIContent(text), width) + 2f * Margin;
            Rect box = new Rect(Screen.width - width - Margin, Margin + 20f, width, height);
            // Twice: one box of the default skin is too transparent over a bright sky.
            GUI.Box(box, "");
            GUI.Box(box, "");
            GUI.Label(new Rect(box.x + Margin, box.y + Margin, width - 2f * Margin, height - 2f * Margin), text, style);
        }
    }

    // perf <seconds>: frame times over the given time, for finding stutters: frames, average frame
    // rate, median, 95th percentile, and slowest frame, the frames over 50 and 100 ms, and when
    // (seconds into the sample) the slowest ten came. Real clock, so it also measures while paused.
    internal static class DevPerf
    {
        internal static string Start(string[] a)
        {
            float seconds = a.Length > 1 ? float.Parse(a[1], NumberStyles.Float, CultureInfo.InvariantCulture) : 10f;
            if (DevConsole.Instance == null) { return "no console object"; }
            DevConsole.Instance.StartCoroutine(Sample(seconds));
            return "measuring frame times for " + seconds.ToString("0.#", CultureInfo.InvariantCulture) + " s";
        }

        static System.Collections.IEnumerator Sample(float seconds)
        {
            var times = new List<float>();
            var at = new List<float>();
            float start = Time.realtimeSinceStartup;
            float last = start;
            yield return null;
            while (Time.realtimeSinceStartup - start < seconds)
            {
                float now = Time.realtimeSinceStartup;
                times.Add((now - last) * 1000f);
                at.Add(now - start);
                last = now;
                yield return null;
            }
            if (times.Count == 0) { DevConsole.Instance.Report("perf: no frames"); yield break; }
            var sorted = new List<float>(times);
            sorted.Sort();
            float total = 0f;
            int over50 = 0, over100 = 0;
            foreach (float t in times) { total += t; if (t > 50f) { over50++; } if (t > 100f) { over100++; } }
            var slow = new List<int>();
            for (int i = 0; i < times.Count; i++) { slow.Add(i); }
            slow.Sort((x, y) => times[y].CompareTo(times[x]));
            var sb = new StringBuilder();
            sb.AppendFormat(CultureInfo.InvariantCulture, "perf: {0} frames in {1:0.0} s, {2:0.0} fps, median {3:0.0} ms, p95 {4:0.0} ms, max {5:0.0} ms, over 50 ms {6}, over 100 ms {7}; slowest at",
                times.Count, total / 1000f, times.Count / (total / 1000f), sorted[sorted.Count / 2], sorted[(int)(sorted.Count * 0.95f)], sorted[sorted.Count - 1], over50, over100);
            for (int i = 0; i < Math.Min(10, slow.Count); i++) { sb.AppendFormat(CultureInfo.InvariantCulture, " {0:0.0}s/{1:0}ms", at[slow[i]], times[slow[i]]); }
            DevConsole.Instance.Report(sb.ToString());
        }
    }
}
