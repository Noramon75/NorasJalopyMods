using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Linq;
using Microsoft.Win32;

namespace NorasJalopyMods.Core
{
    // Choosing the game folder, without any window: the folder saved by the last run, the check of a
    // folder the user picked, the Steam libraries to offer, and the title text of the app windows.
    public static class GameChoice
    {
        // The title of the app windows: the app name, mark appended.
        public static string Title(string mark) => "Noras Jalopy Mods" + mark;

        // "v2.0-prev (Build: 68)": major.minor (patch if not 0), the suffix until the release, and the
        // build number of a package build (scripts/package.sh). The build number is shown only for a
        // version with a suffix (2.5-prev) or the debug console build (devBuild), where several builds
        // share one version; a release shows its version alone.
        public static string VersionLabel(Assembly app, bool devBuild = false)
        {
            string info = app.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            string number = VersionText.Short(info) ?? app.GetName().Version.ToString(2);
            string build = app.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(a => a.Key == "BuildNumber")?.Value;
            return VersionLabel(number, build, devBuild);
        }

        public static string VersionLabel(string number, string build, bool devBuild)
        {
            bool showBuild = !string.IsNullOrEmpty(build) && (number.Contains('-') || devBuild);
            return "v" + number + (showBuild ? " (Build: " + build + ")" : "");
        }

        // The game folder saved by the last run, or null when there is none or it is not usable.
        public static GameFolder LoadSaved(AppPaths paths)
        {
            try
            {
                string saved = AppSettings.LoadGamePath(paths);
                string dir = saved == null ? null : GameFolder.Normalize(saved);
                if (dir == null) { return null; }
                var game = GameFolder.Inspect(dir, paths);
                if (game.State == DllState.Unsupported) { AppLog.Log(Level.Warn, "saved game folder " + dir + " is not supported (" + game.DllHash + ")"); return null; }
                return game;
            }
            catch (Exception e) when (!(e is OutOfMemoryException)) { AppLog.Log(Level.Warn, "saved game folder could not be read: " + e.Message); return null; }
        }

        // Checks a folder the user chose. Returns the supported game folder (and saves its path for
        // the next run), or null with the message to show.
        public static GameFolder Check(AppPaths paths, string chosen, out string error)
        {
            error = null;
            string dir = GameFolder.Normalize(chosen);
            if (dir == null)
            {
                AppLog.Log(Level.Warn, "no Jalopy installation in " + chosen);
                error = "No Jalopy installation was found in\n" + chosen + "\n\nChoose the folder that contains Jalopy.exe.";
                return null;
            }
            GameFolder game;
            try { game = GameFolder.Inspect(dir, paths); }
            catch (Exception e) when (!(e is OutOfMemoryException))
            {
                AppLog.Log(Level.Error, "game folder " + dir + " could not be read: " + e.Message);
                error = "The game folder could not be read:\n" + e.Message;
                return null;
            }
            if (game.State == DllState.Unsupported)
            {
                AppLog.Log(Level.Warn, "game folder " + dir + " is not supported (" + game.DllHash + ")");
                error = UnsupportedText(game);
                return null;
            }
            AppSettings.SaveGamePath(paths, dir);
            AppLog.Log(Level.Info, "game folder chosen: " + dir);
            return game;
        }

        public static string UnsupportedText(GameFolder game) =>
            "This Jalopy version is not supported.\n\n" +
            "Noras Jalopy Mods works only with game version 1.0 (original_jalopy on Steam, 1.09 on GOG). Check the internet for how to switch the version. " +
            "The game file Assembly-UnityScript.dll in this folder is not the one of version 1.0, and no backup of it was found.\n\n" +
            (game.BuildInfo != null ? game.BuildInfo + "\n" : "") + "SHA-256: " + game.DllHash;

        // The Jalopy folders found in the Steam libraries (the Steam root comes from the registry).
        public static IList<string> SteamInstalls()
        {
            var roots = new List<string>();
            if (!OperatingSystem.IsWindows()) { return roots; }
            foreach (var key in new[] { (RegistryHive.CurrentUser, @"Software\Valve\Steam", "SteamPath"), (RegistryHive.LocalMachine, @"SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath") })
            {
                try
                {
                    using (var hive = RegistryKey.OpenBaseKey(key.Item1, RegistryView.Default))
                    using (var k = hive.OpenSubKey(key.Item2))
                    {
                        if (k?.GetValue(key.Item3) is string s) { roots.Add(s.Replace('/', '\\')); }
                    }
                }
                catch (Exception e) when (e is System.Security.SecurityException || e is UnauthorizedAccessException || e is IOException) { }
            }
            try { return SteamLocator.FindJalopy(roots); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return new List<string>(); }
        }
    }
}
