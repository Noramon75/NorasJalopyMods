using System;
using System.IO;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace NorasJalopyMods
{
    // The log file of this game start, %APPDATA%\NorasJalopyMods\logs\game-<date>_<time>.log,
    // written at every start with the mod's own lines (ModLog decides which). With
    // "Debug messages & logs" it also gets every line the game logs itself (its Debug.Log lines and
    // errors with their stack traces). Unity's output_log.txt is overwritten at every start; these
    // files are kept until the app deletes them, except that only the newest Keep game logs stay.
    public static class LogFile
    {
        const int Keep = 30;
        const string Own = "[NorasJalopyMods] ";
        static string path;
        static bool started;
        static bool noiseNoted;

        // Called once when the settings are loaded; withGame: also the game's own log lines.
        public static void Start(bool withGame)
        {
            if (started) { return; }
            started = true;
            try
            {
                string dir = Path.Combine(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), SettingsFormat.FolderName), SettingsFormat.LogFolderName);
                Directory.CreateDirectory(dir);
                Prune(dir);
                // Outside Unity (tests) the engine call fails and no file is created.
                if (withGame) { Register(); } else { Touch(); }
                path = Path.Combine(dir, "game-" + DateTime.Now.ToString("yyyy-MM-dd_HHmmss") + ".log");
                Append("Noras Jalopy Mods log, game assembly " + typeof(LogFile).Assembly.GetName().Version + (withGame ? ", with the game's own lines" : ""));
            }
            catch (Exception) { path = null; }
        }

        // A line of the mod (ModLog), with its level.
        public static void Write(Level level, string message)
        {
            Append(ModLog.Tag(level) + message);
        }

        static void Prune(string dir)
        {
            string[] files = Directory.GetFiles(dir, "game-*.log");
            if (files.Length < Keep) { return; }
            Array.Sort(files, StringComparer.Ordinal);
            for (int i = 0; i <= files.Length - Keep; i++)
            {
                try { File.Delete(files[i]); } catch (Exception) { }
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Register() { Application.RegisterLogCallback(Handle); }

        // An engine call, so that outside Unity no file is created either.
        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Touch() { var unused = Application.loadedLevel; }

        // The game's own lines. Must not log itself: Debug.Log here would call it again. The mod's
        // own lines are in the file already (Write).
        static void Handle(string message, string stackTrace, LogType type)
        {
            if (message != null && message.StartsWith(Own, StringComparison.Ordinal)) { return; }
            if (LogNoise.IsNoise(message))
            {
                // Said once per file, so the gap is explained.
                if (!noiseNoted) { noiseNoted = true; Append("(Repeated game warnings, the uncle's path search \"Couldn't find ... node\" and \"CollisionMeshData couldn't be created\", are left out of this file; output_log.txt has them.)"); }
                return;
            }
            if (type == LogType.Log) { Append("game: " + message); return; }
            Append("game " + type + ": " + message + (string.IsNullOrEmpty(stackTrace) ? "" : Environment.NewLine + stackTrace.TrimEnd()));
        }

        static void Append(string line)
        {
            if (path == null) { return; }
            try { File.AppendAllText(path, DateTime.Now.ToString("HH:mm:ss.fff") + " " + line + Environment.NewLine); }
            catch (Exception) { }
        }
    }
}
