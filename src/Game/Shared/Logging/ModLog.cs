using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using UnityEngine;

namespace NorasJalopyMods
{
    // The one logging mechanism of the mod assembly: the code only says Log(level, message)
    // (with "using static NorasJalopyMods.ModLog"), and this proxy decides where a line goes.
    // - The log file of this game start (LogFile) and the game's output_log.txt: Info and up by
    //   default, from Debug up with "Debug messages & logs" (mods.ini DebugMessages), from Trace up
    //   with "More details" as well (MoreDetails).
    // - The screen (top left, yellow, MessageOverlay): nothing by default; with Debug messages
    //   the same lines as the file.
    // A line whose text (digits ignored) was written less than Interval seconds ago is left out,
    // so lines that repeat every frame or tick do not flood file and screen.
    // Levels by meaning: Error a mod failed; Warn a mod cannot act as meant (something missing);
    // Info a mod acted or set itself up; Debug why an action did nothing and the values a test
    // needs; Trace what repeats while playing (wear ticks, route checks, single steps).
    public static class ModLog
    {
        const float Interval = 5f;
        const string Prefix = "[NorasJalopyMods] ";
        static readonly Dictionary<string, float> lastWritten = new Dictionary<string, float>();
        static Level fileLevel = Level.Info;
        static bool screen;
        static bool configured;
        static bool overlayFailed;

        // Set by Settings when mods.ini has been read.
        internal static void Configure(bool debug, bool moreDetails)
        {
            fileLevel = debug ? (moreDetails ? Level.Trace : Level.Debug) : Level.Info;
            screen = debug;
            configured = true;
        }

        // Whether a line of this level would be written; for callers that build a costly text.
        public static bool On(Level level)
        {
            if (!configured) { Settings.EnsureLoaded(); }
            return level >= fileLevel;
        }

        public static void Log(Level level, string message)
        {
            try
            {
                if (!On(level) || message == null) { return; }
                if (Repeated(message)) { return; }
                LogFile.Write(level, message);
                ToUnity(level, Prefix + Tag(level) + message);
                if (screen && !overlayFailed) { ShowNow(message); }
            }
            catch (Exception) { }
        }

        internal static string Tag(Level level)
        {
            switch (level)
            {
                case Level.Trace: return "trace: ";
                case Level.Debug: return "debug: ";
                case Level.Warn: return "warning: ";
                case Level.Error: return "error: ";
                default: return "";
            }
        }

        // Engine calls in their own methods: outside Unity (the Windows checks) only calling
        // them fails, not the caller.
        [MethodImpl(MethodImplOptions.NoInlining)]
        static bool Repeated(string message)
        {
            string key = WithoutDigits(message);
            float now = Time.realtimeSinceStartup;
            float last;
            if (lastWritten.TryGetValue(key, out last) && now - last < Interval) { return true; }
            lastWritten[key] = now;
            return false;
        }

        static string WithoutDigits(string s)
        {
            var sb = new StringBuilder(s.Length);
            foreach (char c in s) { if (!char.IsDigit(c)) { sb.Append(c); } }
            return sb.ToString();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void ToUnity(Level level, string line)
        {
            if (level == Level.Error) { UnityEngine.Debug.LogError(line); }
            else if (level == Level.Warn) { UnityEngine.Debug.LogWarning(line); }
            else { UnityEngine.Debug.Log(line); }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void ShowNow(string message)
        {
            try { MessageOverlay.Add(message, Time.realtimeSinceStartup); }
            catch (Exception e) { overlayFailed = true; LogFile.Write(Level.Warn, "on-screen messages unavailable: " + e.Message); }
        }
    }
}
