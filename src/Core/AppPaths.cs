using System;
using System.IO;
using System.Text;

namespace NorasJalopyMods.Core
{
    // Everything the app stores lives in one folder, by default %APPDATA%\NorasJalopyMods:
    // mods.ini and keys.ini (read by the game; keys.ini is written by the game), app.ini (game path), backups\<game folder id>\ (original DLL),
    // logs\ (written by the game while debug messages are on).
    public sealed class AppPaths
    {
        public AppPaths(string root) { Root = root; }

        public static AppPaths Default => new AppPaths(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), SettingsFormat.FolderName));

        public string Root { get; }
        public string ModSettingsFile => Path.Combine(Root, SettingsFormat.FileName);
        public string KeyBindingsFile => Path.Combine(Root, SettingsFormat.KeysFileName);
        public string AppSettingsFile => Path.Combine(Root, "app.ini");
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

        // The game's own save folder (Unity's persistentDataPath of MinskWorks/Jalopy): the
        // user's AppData\LocalLow\MinskWorks\Jalopy.
        public static string SaveGameDir => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "AppData", "LocalLow", "MinskWorks", "Jalopy");

        public static string FolderId(string gameDir)
        {
            string normalized = Path.GetFullPath(gameDir).TrimEnd('\\', '/').ToLowerInvariant();
            return Hashes.Sha256(Encoding.UTF8.GetBytes(normalized)).Substring(0, 16);
        }
    }

    // app.ini: "GamePath=<folder>".
    public static class AppSettings
    {
        public static string LoadGamePath(AppPaths paths)
        {
            if (!File.Exists(paths.AppSettingsFile)) { return null; }
            var values = SettingsFormat.Parse(File.ReadAllLines(paths.AppSettingsFile));
            string path;
            return values.TryGetValue("GamePath", out path) && path.Length > 0 ? path : null;
        }

        public static void SaveGamePath(AppPaths paths, string gamePath)
        {
            Directory.CreateDirectory(paths.Root);
            FileUtil.WriteAtomic(paths.AppSettingsFile, Encoding.UTF8.GetBytes("# Noras Jalopy Mods app settings\r\nGamePath=" + gamePath + "\r\n"));
        }
    }
}
