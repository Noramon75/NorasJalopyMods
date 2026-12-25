using System;
using System.Collections.Generic;
using UnityEngine;

namespace NorasJalopyMods
{
    // Draws the World info lines and below them the recent messages in the top left corner, the
    // Weekdays line in the top right corner, and white notes (Route info) in the upper centre.
    // Created on the first message or note, or by World info or Weekdays in the game scene, and kept
    // across scene loads.
    public class MessageOverlay : MonoBehaviour
    {
        const float Duration = 6f;
        // At most this many debug messages in the top left corner, below the World info lines (the
        // newest win).
        const int MaxLines = 10;
        const int MaxNotes = 8;
        const float LineHeight = 22f;
        // The Weekdays line is a little larger than the other texts (font 16).
        const int WeekdaySize = 20;
        const float WeekdayHeight = 28f;
        static MessageOverlay instance;
        static readonly List<KeyValuePair<string, float>> lines = new List<KeyValuePair<string, float>>();
        static readonly List<KeyValuePair<string, float>> notes = new List<KeyValuePair<string, float>>();
        GUIStyle style;
        GUIStyle shadow;
        GUIStyle white;
        GUIStyle whiteShadow;
        GUIStyle weekday;
        GUIStyle weekdayShadow;

        public static void Ensure()
        {
            if (instance != null) { return; }
            GameObject go = new GameObject("NorasJalopyMods.Messages");
            UnityEngine.Object.DontDestroyOnLoad(go);
            instance = go.AddComponent(typeof(MessageOverlay)) as MessageOverlay;
            // Unity may refuse a component from an assembly it did not build; then it logs an
            // error and returns null. Without this check every message would add a new object.
            if ((object)instance == null)
            {
                UnityEngine.Object.Destroy(go);
                throw new InvalidOperationException("the overlay component could not be added");
            }
        }

        public static void Add(string text, float now)
        {
            Ensure();
            lines.Add(new KeyValuePair<string, float>("[Noras Jalopy Mods] " + text, now));
            if (lines.Count > MaxLines) { lines.RemoveAt(0); }
        }

        // A note shown for the given time instead of the usual six seconds.
        public static void AddNote(string text, float now, float seconds)
        {
            AddNote(text, now + seconds - Duration);
        }

        // A white text for Duration seconds, independent of the debug switch and without prefix
        // (Route info).
        public static void AddNote(string text, float now)
        {
            Ensure();
            notes.Add(new KeyValuePair<string, float>(text, now));
            if (notes.Count > MaxNotes) { notes.RemoveAt(0); }
        }

        // Takes a note away before its time is up.
        public static void RemoveNote(string text) { notes.RemoveAll(n => n.Key == text); }

        void OnGUI()
        {
            float now = Time.realtimeSinceStartup;
            lines.RemoveAll(l => now - l.Value > Duration);
            notes.RemoveAll(l => now - l.Value > Duration);
            string[] info = QolInfoText.Lines();
            string day = QolWeekdays.Line();
            if (lines.Count == 0 && notes.Count == 0 && info == null && day == null) { return; }
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { fontSize = 16 };
                style.normal.textColor = new Color(1f, 0.85f, 0.2f);
                shadow = new GUIStyle(style);
                shadow.normal.textColor = Color.black;
                white = new GUIStyle(style);
                white.normal.textColor = Color.white;
                whiteShadow = new GUIStyle(shadow);
                weekday = new GUIStyle(white) { fontSize = WeekdaySize, alignment = TextAnchor.UpperRight };
                weekdayShadow = new GUIStyle(shadow) { fontSize = WeekdaySize, alignment = TextAnchor.UpperRight };
            }
            // World info: top left, one line each.
            int top = 0;
            if (info != null)
            {
                white.alignment = TextAnchor.UpperLeft;
                whiteShadow.alignment = TextAnchor.UpperLeft;
                top = info.Length;
                // The counts are coloured with rich text; the shadow draws the text without tags.
                white.richText = true;
                for (int i = 0; i < top; i++)
                {
                    var r = new Rect(12f, 10f + LineHeight * i, Screen.width - 24f, LineHeight);
                    GUI.Label(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), InfoStrings.Plain(info[i]), whiteShadow);
                    GUI.Label(r, info[i], white);
                }
                white.richText = false;
            }
            // Weekdays: one larger line in the top right corner, above the clock of Camera views:
            // instruments in the views from outside the car.
            if (day != null) { Draw(new Rect(12f, 10f, Screen.width - 24f, WeekdayHeight), day, weekday, weekdayShadow); }
            // Debug messages: top left, below the World info lines when that mod is on.
            int first = Math.Max(0, lines.Count - MaxLines);
            for (int i = first; i < lines.Count; i++)
            {
                Draw(new Rect(12f, 10f + LineHeight * (i - first + top) + (top > 0 ? 6f : 0f), Screen.width - 24f, LineHeight), lines[i].Key, style, shadow);
            }
            // Notes: upper centre, below the corner texts, so they do not run into debug lines.
            white.alignment = TextAnchor.UpperCenter;
            whiteShadow.alignment = TextAnchor.UpperCenter;
            for (int i = 0; i < notes.Count; i++)
            {
                Draw(new Rect(12f, Screen.height * 0.2f + LineHeight * i, Screen.width - 24f, LineHeight), notes[i].Key, white, whiteShadow);
            }
        }

        static void Draw(Rect r, string text, GUIStyle front, GUIStyle back)
        {
            GUI.Label(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), text, back);
            GUI.Label(r, text, front);
        }
    }
}
