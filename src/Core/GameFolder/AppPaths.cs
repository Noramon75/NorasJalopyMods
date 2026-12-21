using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace NorasJalopyMods.Core
{
    // Everything the app stores lives in one folder, by default %APPDATA%\NorasJalopyMods:
    // mods.ini and keys.ini (read by the game; keys.ini is written by the game), app.ini (game path),
    // backups\<game folder id>\ (original DLL), logs\ (one file per game start and
    // the app's own). The debug console build keeps the same files in the subfolder debug.
    public sealed class AppPaths
    {
        // saveDir: the game's save folder the app reads and changes (default SaveGameDir; tests give
        // their own). otherRoot: the settings folder of the other build (release or debug console),
        // which installs into the same game folders, so the original DLL is also looked for in its
        // backups (null: none).
        public AppPaths(string root, string saveDir = null, string otherRoot = null)
        {
            Root = root;
            OtherRoot = otherRoot;
            SaveDir = saveDir ?? SaveGameDir;
        }

        static string DefaultRoot => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), SettingsFormat.FolderName);

        public static AppPaths Default => new AppPaths(DefaultRoot, null, Path.Combine(DefaultRoot, SettingsFormat.DebugFolderName));

        // The debug console build: the same files in the subfolder debug of the main folder.
        public static AppPaths DebugConsole => new AppPaths(Path.Combine(DefaultRoot, SettingsFormat.DebugFolderName), null, DefaultRoot);

        public string Root { get; }
        public string OtherRoot { get; }
        public string SaveDir { get; }
        public string ModSettingsFile => Path.Combine(Root, SettingsFormat.FileName);
        public string KeyBindingsFile => Path.Combine(Root, SettingsFormat.KeysFileName);
        public string AppSettingsFile => Path.Combine(Root, "app.ini");
        // Hard mode's pending reset of the save (HardModeMarker), read and deleted by the game.
        public string HardModeResetFile => Path.Combine(Root, BigHardModeRules.MarkerFile);
        public string LogDir => Path.Combine(Root, SettingsFormat.LogFolderName);

        // The game's log files ("*.log" in LogDir).
        public string[] LogFiles() => Directory.Exists(LogDir) ? Directory.GetFiles(LogDir, "*.log") : new string[0];

        // Deletes the log files and returns how many were deleted; a file still open by a running
        // game is left alone.
        public int DeleteLogFiles()
        {
            int deleted = 0;
            foreach (string file in LogFiles())
            {
                try { File.Delete(file); deleted++; }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
            return deleted;
        }

        // Backups are kept per game folder, so a backup of one installation is never used for another.
        public string BackupDir(string gameDir) => Path.Combine(Root, "backups", FolderId(gameDir));

        // The same backup folder of the other build, or null; only read from, when the original is
        // recovered.
        public string OtherBackupDir(string gameDir) => OtherRoot == null ? null : Path.Combine(OtherRoot, "backups", FolderId(gameDir));

        // Full copies of the save folder made before the app changes it (SaveBackup).
        public string SaveBackupDir => Path.Combine(Root, "save-backups");

        // The game's own save folder (Unity's persistentDataPath of MinskWorks/Jalopy): the
        // user's AppData\LocalLow\MinskWorks\Jalopy.
        public static string SaveGameDir => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "AppData", "LocalLow", "MinskWorks", "Jalopy");

        // A path as the app shows it: the user's folders as %APPDATA%, %LOCALAPPDATA%, or
        // %USERPROFILE% (saves width). Matches whole folder names only, ignoring
        // case; other paths stay as they are.
        public static string Short(string path) => Short(path, new[]
        {
            new KeyValuePair<string, string>("APPDATA", Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)),
            new KeyValuePair<string, string>("LOCALAPPDATA", Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)),
            new KeyValuePair<string, string>("USERPROFILE", Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)),
        });

        public static string Short(string path, IEnumerable<KeyValuePair<string, string>> folders)
        {
            if (string.IsNullOrEmpty(path)) { return path; }
            // The longest folder first, so %APPDATA% wins over %USERPROFILE%.
            foreach (var folder in folders.Where(f => !string.IsNullOrEmpty(f.Value)).OrderByDescending(f => f.Value.TrimEnd('\\', '/').Length))
            {
                string root = folder.Value.TrimEnd('\\', '/');
                if (!path.StartsWith(root, StringComparison.OrdinalIgnoreCase)) { continue; }
                if (path.Length == root.Length) { return "%" + folder.Key + "%"; }
                char next = path[root.Length];
                if (next == '\\' || next == '/') { return "%" + folder.Key + "%" + path.Substring(root.Length); }
            }
            return path;
        }

        public static string FolderId(string gameDir)
        {
            string normalized = Path.GetFullPath(gameDir).TrimEnd('\\', '/').ToLowerInvariant();
            return Hashes.Sha256(Encoding.UTF8.GetBytes(normalized)).Substring(0, 16);
        }
    }

    // app.ini: "GamePath=<folder>", "RadioSource=<playlist or folder>" (Radio plays your own music). Settings of
    // the app only; the game never reads them.
    public static class AppSettings
    {
        public static string LoadGamePath(AppPaths paths) => Load(paths, "GamePath");

        public static void SaveGamePath(AppPaths paths, string gamePath) => Save(paths, "GamePath", gamePath);

        internal static string Load(AppPaths paths, string key)
        {
            if (!File.Exists(paths.AppSettingsFile)) { return null; }
            var values = SettingsFormat.Parse(File.ReadAllLines(paths.AppSettingsFile));
            string value;
            return values.TryGetValue(key, out value) && value.Length > 0 ? value : null;
        }

        // Sets one key and keeps the others.
        internal static void Save(AppPaths paths, string key, string value)
        {
            var values = File.Exists(paths.AppSettingsFile) ? SettingsFormat.Parse(File.ReadAllLines(paths.AppSettingsFile)) : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            values[key] = value ?? "";
            var sb = new StringBuilder("# Noras Jalopy Mods app settings\r\n");
            foreach (var kv in values.Where(kv => kv.Value.Length > 0)) { sb.Append(kv.Key).Append('=').Append(kv.Value).Append("\r\n"); }
            Directory.CreateDirectory(paths.Root);
            FileUtil.WriteAtomic(paths.AppSettingsFile, Encoding.UTF8.GetBytes(sb.ToString()));
        }
    }
}
