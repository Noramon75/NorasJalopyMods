using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace NorasJalopyMods
{
    // Debug messages (setting "DebugMessages"): a short on-screen line whenever a mod acts, so
    // cheats can be checked in game. Every message also goes to output_log.txt. Repeated messages
    // with the same key are shown at most once per Interval seconds.
    public static class Messages
    {
        const float Interval = 5f;
        static readonly Dictionary<string, float> lastShown = new Dictionary<string, float>();
        static bool? enabled;
        static bool? hideWear;
        static bool overlayFailed;

        public static bool Enabled
        {
            get
            {
                if (enabled == null) { enabled = Settings.On(ModKeys.DebugMessages); }
                return enabled.Value;
            }
        }

        // The game scene; the main menu runs a car of its own (consumption, mirrors), whose
        // messages would mean nothing there.
        const string GameScene = "Scn2_CheckpointBravo";

        public static void Show(string key, string text)
        {
            if (!Enabled || IsHiddenWear(key)) { return; }
            try
            {
                if (!InGame()) { return; }
                ShowNow(key, text);
            }
            catch (Exception e) { Settings.Log("message failed: " + e.Message); }
        }

        // A mod acted: with debug messages on, one line "mod acted: …" in the log only (at most once
        // every Interval seconds per key, like Show). The screen shows only what explains why a
        // pressed key did nothing (Show).
        public static void Log(string key, string text)
        {
            if (!Enabled || IsHiddenWear(key)) { return; }
            try { LogNow(key, text); }
            catch (Exception e) { Settings.Log("message failed: " + e.Message); }
        }

        // Engine calls (Time) in their own method, as in ShowNow: outside Unity (the Windows checks)
        // only calling it fails, not the caller.
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void LogNow(string key, string text)
        {
            float now = Time.realtimeSinceStartup;
            float last;
            if (lastShown.TryGetValue(key, out last) && now - last < Interval) { return; }
            lastShown[key] = now;
            Settings.Log("mod acted: " + text);
        }

        // For the few messages that belong to the title screen (Pre-compile game code), which
        // Show leaves out (the line never appeared).
        public static void ShowAnywhere(string key, string text)
        {
            if (!Enabled) { return; }
            try { ShowNow(key, text); }
            catch (Exception e) { Settings.Log("message failed: " + e.Message); }
        }

        // "Hide wear and drain messages" (they fill the log and say little).
        static bool IsHiddenWear(string key)
        {
            if (hideWear == null) { hideWear = Settings.On(ModKeys.HideWearMessages); }
            if (!hideWear.Value) { return false; }
            return key.StartsWith("NoWear.", StringComparison.Ordinal) || key.StartsWith("NoDrain.", StringComparison.Ordinal) || key == ModKeys.BatteryWhileEngineRuns;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static bool InGame() { return Application.loadedLevelName == GameScene; }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void ShowNow(string key, string text)
        {
            float now = Time.realtimeSinceStartup;
            float last;
            if (lastShown.TryGetValue(key, out last) && now - last < Interval) { return; }
            lastShown[key] = now;
            Settings.Log("mod acted: " + text);
            if (!overlayFailed)
            {
                try { MessageOverlay.Add(text, now); }
                catch (Exception e) { overlayFailed = true; Settings.Log("on-screen messages unavailable: " + e.Message); }
            }
        }
    }

    // Draws the World info lines and below them the recent messages in the top left corner, and white
    // notes (Route info) in the upper centre.
    // Created on the first message or note, or by World info at the start of the game scene, and
    // kept across scene loads.
    public class MessageOverlay : MonoBehaviour
    {
        const float Duration = 6f;
        // At most this many debug messages in the top left corner, below the World info lines (the
        // newest win).
        const int MaxLines = 10;
        const int MaxNotes = 8;
        const float LineHeight = 22f;
        static MessageOverlay instance;
        static readonly List<KeyValuePair<string, float>> lines = new List<KeyValuePair<string, float>>();
        static readonly List<KeyValuePair<string, float>> notes = new List<KeyValuePair<string, float>>();
        GUIStyle style;
        GUIStyle shadow;
        GUIStyle white;
        GUIStyle whiteShadow;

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

        // A white text for Duration seconds, independent of the debug switch and without prefix
        // (Route info).
        public static void AddNote(string text, float now)
        {
            Ensure();
            notes.Add(new KeyValuePair<string, float>(text, now));
            if (notes.Count > MaxNotes) { notes.RemoveAt(0); }
        }

        void OnGUI()
        {
            float now = Time.realtimeSinceStartup;
            lines.RemoveAll(l => now - l.Value > Duration);
            notes.RemoveAll(l => now - l.Value > Duration);
            string[] info = QolInfoText.Lines();
            if (lines.Count == 0 && notes.Count == 0 && info == null) { return; }
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { fontSize = 16 };
                style.normal.textColor = new Color(1f, 0.85f, 0.2f);
                shadow = new GUIStyle(style);
                shadow.normal.textColor = Color.black;
                white = new GUIStyle(style);
                white.normal.textColor = Color.white;
                whiteShadow = new GUIStyle(shadow);
            }
            // World info: top left, one line each.
            int top = 0;
            if (info != null)
            {
                white.alignment = TextAnchor.UpperLeft;
                whiteShadow.alignment = TextAnchor.UpperLeft;
                top = info.Length;
                for (int i = 0; i < top; i++) { Draw(new Rect(12f, 10f + LineHeight * i, Screen.width - 24f, LineHeight), info[i], white, whiteShadow); }
            }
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
