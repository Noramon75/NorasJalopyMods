using System;
using System.IO;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace NorasJalopyMods
{
    // Debug log files (with DebugMessages on): every line the game logs during this game start
    // (its own Debug.Log lines and errors with their stack traces, and the mods' lines) also goes
    // to a new file %APPDATA%\NorasJalopyMods\logs\game-<date>_<time>.log. Unity's output_log.txt
    // is overwritten at every start; these files are kept until the app deletes them.
    public static class LogFile
    {
        static string path;
        static bool started;
        static bool noiseNoted;

        // Called once when the settings are loaded and DebugMessages is on.
        public static void Start()
        {
            if (started) { return; }
            started = true;
            try
            {
                // Outside Unity (tests) the engine call fails and no file is created.
                Register();
                string dir = Path.Combine(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), SettingsFormat.FolderName), SettingsFormat.LogFolderName);
                Directory.CreateDirectory(dir);
                path = Path.Combine(dir, "game-" + DateTime.Now.ToString("yyyy-MM-dd_HHmmss") + ".log");
                Write("Noras Jalopy Mods log, game assembly " + typeof(LogFile).Assembly.GetName().Version);
            }
            catch (Exception) { path = null; }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Register() { Application.RegisterLogCallback(Handle); }

        // Must not log itself: Debug.Log here would call it again.
        static void Handle(string message, string stackTrace, LogType type)
        {
            if (LogNoise.IsNoise(message))
            {
                // Said once per file, so the gap is explained.
                if (!noiseNoted) { noiseNoted = true; Write("(Repeated game warnings, the uncle's path search \"Couldn't find ... node\" and \"CollisionMeshData couldn't be created\", are left out of this file; output_log.txt has them.)"); }
                return;
            }
            if (type == LogType.Log) { Write(message); return; }
            Write(type + ": " + message + (string.IsNullOrEmpty(stackTrace) ? "" : Environment.NewLine + stackTrace.TrimEnd()));
        }

        static void Write(string line)
        {
            if (path == null) { return; }
            try { File.AppendAllText(path, DateTime.Now.ToString("HH:mm:ss.fff") + " " + line + Environment.NewLine); }
            catch (Exception) { }
        }
    }
}
