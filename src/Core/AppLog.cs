using System;
using System.IO;

namespace NorasJalopyMods.Core
{
    // The app's own log: %APPDATA%\NorasJalopyMods\logs\app-<date>.log, one file per day, next to
    // the game's log files (the app's "Delete the log files" deletes both). Info and up are always
    // written; Debug as well while "Debug messages & logs" is on. Only the newest Keep app logs
    // stay. Writing never throws: a log that cannot be written is left out.
    public static class AppLog
    {
        const int Keep = 30;
        static readonly object gate = new object();
        static string dir;
        static bool debug;

        public static void Init(string logDir)
        {
            dir = logDir;
            try
            {
                Directory.CreateDirectory(dir);
                string[] files = Directory.GetFiles(dir, "app-*.log");
                Array.Sort(files, StringComparer.Ordinal);
                for (int i = 0; i <= files.Length - Keep; i++) { try { File.Delete(files[i]); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
        }

        public static bool Debug { get => debug; set => debug = value; }

        public static void Log(Level level, string message)
        {
            if (dir == null || level < (debug ? Level.Debug : Level.Info)) { return; }
            string tag = level == Level.Error ? "error: " : level == Level.Warn ? "warning: " : level == Level.Debug ? "debug: " : level == Level.Trace ? "trace: " : "";
            lock (gate)
            {
                try
                {
                    File.AppendAllText(Path.Combine(dir, "app-" + DateTime.Now.ToString("yyyy-MM-dd") + ".log"),
                        DateTime.Now.ToString("HH:mm:ss.fff") + " " + tag + message + Environment.NewLine);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            }
        }
    }
}
