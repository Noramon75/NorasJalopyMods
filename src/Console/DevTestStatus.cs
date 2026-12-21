using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace NorasJalopyMods
{
    // Status block of a running game test: the test driver writes test-status.txt into the debug
    // folder (plain text, at most a few lines, shown as they are) about once a second while a case
    // runs and removes it at the end. This draws the lines as a small white label with a dark
    // outline, a line that starts with "Background test" in green and one with "Foreground test" in
    // red (so the player sees without reading whether mouse and keyboard are free), centred
    // slightly above the crosshair, as long as the file exists and was written
    // within StaleSeconds (a driver that died leaves a stale file behind, which stays hidden).
    // The file's modification time is checked every PollInterval seconds, its text read only when
    // that changed. The label is not drawn in the frame of a screenshot (HideForScreenshot), so
    // test images stay clean. It takes no input and does not touch the console line.
    public class DevTestStatus : MonoBehaviour
    {
        const string FileName = "test-status.txt";
        const float PollInterval = 0.5f;
        const double StaleSeconds = 10.0;
        const int MaxLines = 8;
        const float OutlineOffset = 1f;
        // Above the crosshair, as a fraction of the screen height.
        const float AboveCentre = 0.12f;

        static readonly Color Background = new Color(0.35f, 1f, 0.35f);
        static readonly Color Foreground = new Color(1f, 0.3f, 0.3f);

        static int hiddenThroughFrame = -1;

        string path;
        float nextPoll;
        DateTime stamp;
        string[] lines;
        bool fresh;
        GUIStyle style;
        GUIStyle shadow;

        // Called where a screenshot is requested: the capture happens at the end of this frame, after
        // its OnGUI, so the label stays out for this frame and the next.
        internal static void HideForScreenshot()
        {
            hiddenThroughFrame = Time.frameCount + 1;
        }

        void Awake()
        {
            path = Path.Combine(SettingsFolder.Path, FileName);
        }

        void Update()
        {
            if (Time.realtimeSinceStartup < nextPoll) { return; }
            nextPoll = Time.realtimeSinceStartup + PollInterval;
            try { Poll(); }
            catch (Exception) { fresh = false; }
        }

        void Poll()
        {
            if (!File.Exists(path)) { fresh = false; lines = null; stamp = DateTime.MinValue; return; }
            DateTime written = File.GetLastWriteTimeUtc(path);
            fresh = (DateTime.UtcNow - written).TotalSeconds <= StaleSeconds;
            if (!fresh || written == stamp) { return; }
            string text;
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var reader = new StreamReader(stream, Encoding.UTF8))
            {
                text = reader.ReadToEnd();
            }
            stamp = written;
            var kept = new System.Collections.Generic.List<string>();
            foreach (string line in text.Split('\n'))
            {
                string t = line.TrimEnd('\r');
                if (t.Trim().Length > 0 && kept.Count < MaxLines) { kept.Add(t); }
            }
            lines = kept.ToArray();
        }

        static Color ColourOf(string line)
        {
            if (line.StartsWith("Background test", StringComparison.OrdinalIgnoreCase)) { return Background; }
            if (line.StartsWith("Foreground test", StringComparison.OrdinalIgnoreCase)) { return Foreground; }
            return Color.white;
        }

        void OnGUI()
        {
            if (!fresh || lines == null || lines.Length == 0 || Time.frameCount <= hiddenThroughFrame) { return; }
            if (Event.current.type != EventType.Repaint) { return; }
            // A file that went stale between two polls.
            if ((DateTime.UtcNow - stamp).TotalSeconds > StaleSeconds + PollInterval + 1.0) { return; }
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label);
                style.alignment = TextAnchor.UpperCenter;
                style.wordWrap = false;
                style.normal.textColor = Color.white;
                style.fontSize = 14;
                shadow = new GUIStyle(style);
                shadow.normal.textColor = new Color(0f, 0f, 0f, 0.85f);
            }
            float width = Mathf.Min(Screen.width, 600f);
            float height = style.CalcHeight(new GUIContent("X"), width);
            float x = (Screen.width - width) / 2f;
            float y = Screen.height * (0.5f - AboveCentre) - height - (lines.Length - 1) * style.lineHeight;
            foreach (string line in lines)
            {
                // The outline: the text in black at the four diagonals, then in its colour on top.
                for (int dx = -1; dx <= 1; dx += 2)
                {
                    for (int dy = -1; dy <= 1; dy += 2)
                    {
                        GUI.Label(new Rect(x + dx * OutlineOffset, y + dy * OutlineOffset, width, height), line, shadow);
                    }
                }
                style.normal.textColor = ColourOf(line);
                GUI.Label(new Rect(x, y, width, height), line, style);
                y += style.lineHeight;
            }
        }
    }
}
