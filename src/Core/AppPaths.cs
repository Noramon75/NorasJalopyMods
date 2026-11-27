using System;
using System.IO;
using System.Text;

namespace NorasJalopyMods.Core
{
    // Everything the app stores lives in one folder, by default %APPDATA%\NorasJalopyMods:
    // mods.ini (read by the game), app.ini (game path), backups\<game folder id>\ (original DLL).
    public sealed class AppPaths
    {
        public AppPaths(string root) { Root = root; }

        public static AppPaths Default => new AppPaths(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), SettingsFormat.FolderName));

        public string Root { get; }
        public string ModSettingsFile => Path.Combine(Root, SettingsFormat.FileName);
        public string AppSettingsFile => Path.Combine(Root, "app.ini");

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
