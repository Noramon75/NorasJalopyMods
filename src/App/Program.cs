using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;
using NorasJalopyMods.Core;

namespace NorasJalopyMods.App
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            var paths = AppPaths.Default;
            AppLog.Init(paths.LogDir);
            AppLog.Log(Level.Info, Title + " started, " + Environment.OSVersion + ", .NET " + Environment.Version);
            GameFolder game = LoadSavedGame(paths) ?? AskForGame(paths, null, initial: true);
            if (game == null) { return; }
            Application.Run(new MainForm(paths, game));
        }

        // The app icon from the managed resource (null, the default icon, when the build had none).
        // Not read from the exe file: Icon.ExtractAssociatedIcon fails for network paths.
        public static System.Drawing.Icon AppIcon
        {
            get
            {
                using (var stream = typeof(Program).Assembly.GetManifestResourceStream("NorasJalopyMods.app.ico"))
                {
                    return stream == null ? null : new System.Drawing.Icon(stream);
                }
            }
        }

        // The mod assembly next to the app; the debug console build has its own (NorasJalopyMods.csproj).
#if DEV_CONSOLE
        public const string ModAssemblySourceFile = "NorasJalopyMods.Game.dev.dll";
        const string DevMark = " [debug console]";
#else
        public const string ModAssemblySourceFile = PatchInfo.ModAssemblyFile;
        const string DevMark = "";
#endif

        // "Noras Jalopy Mods v2.0-prev (Build: 68)": major.minor (patch if not 0), the suffix until the
        // release, and the build number of a package build (scripts/package.sh).
        public static string Title
        {
            get
            {
                string info = typeof(Program).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "";
                int plus = info.IndexOf('+');
                if (plus >= 0) { info = info.Substring(0, plus); }
                int dash = info.IndexOf('-');
                string suffix = dash >= 0 ? info.Substring(dash) : "";
                var v = typeof(Program).Assembly.GetName().Version;
                string number = v.Major + "." + v.Minor + (v.Build > 0 ? "." + v.Build : "");
                string build = typeof(Program).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(a => a.Key == "BuildNumber")?.Value;
                return "Noras Jalopy Mods v" + number + suffix + (string.IsNullOrEmpty(build) ? "" : " (Build: " + build + ")") + DevMark;
            }
        }

        static GameFolder LoadSavedGame(AppPaths paths)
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

        // Asks until a supported game folder is chosen. Null when the user cancels: at the start
        // (initial) only after confirming to close the app, later the current folder stays.
        public static GameFolder AskForGame(AppPaths paths, IWin32Window owner, bool initial)
        {
            string suggestion = AppSettings.LoadGamePath(paths);
            while (true)
            {
                string chosen;
                using (var dialog = new GamePathForm(SteamInstalls(), suggestion)) { chosen = dialog.ShowDialog(owner) == DialogResult.OK ? dialog.SelectedPath : null; }
                if (chosen == null && !initial) { return null; }
                if (chosen == null)
                {
                    var answer = MessageBox.Show(owner, "Noras Jalopy Mods needs the folder of Jalopy to work.\n\nRetry: choose a folder\nCancel: close the app",
                        Title, MessageBoxButtons.RetryCancel, MessageBoxIcon.Information);
                    if (answer == DialogResult.Retry) { continue; }
                    return null;
                }
                suggestion = chosen;
                string dir = GameFolder.Normalize(chosen);
                if (dir == null)
                {
                    AppLog.Log(Level.Warn, "no Jalopy installation in " + chosen);
                    MessageBox.Show(owner, "No Jalopy installation was found in\n" + chosen + "\n\nChoose the folder that contains Jalopy.exe.", Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    continue;
                }
                GameFolder game;
                try { game = GameFolder.Inspect(dir, paths); }
                catch (Exception e) when (!(e is OutOfMemoryException))
                {
                    AppLog.Log(Level.Error, "game folder " + dir + " could not be read: " + e.Message);
                    MessageBox.Show(owner, "The game folder could not be read:\n" + e.Message, Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    continue;
                }
                if (game.State == DllState.Unsupported)
                {
                    AppLog.Log(Level.Warn, "game folder " + dir + " is not supported (" + game.DllHash + ")");
                    MessageBox.Show(owner, UnsupportedText(game), Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    continue;
                }
                AppSettings.SaveGamePath(paths, dir);
                AppLog.Log(Level.Info, "game folder chosen: " + dir);
                return game;
            }
        }

        static string UnsupportedText(GameFolder game) =>
            "This Jalopy version is not supported.\n\n" +
            "Noras Jalopy Mods works only with game version 1.0 (Steam: Properties > Betas > original_jalopy). " +
            "The game file Assembly-UnityScript.dll in this folder is not the one of version 1.0, and no backup of it was found.\n\n" +
            (game.BuildInfo != null ? game.BuildInfo + "\n" : "") + "SHA-256: " + game.DllHash;

        static IList<string> SteamInstalls()
        {
            var roots = new List<string>();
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
                catch (Exception e) when (e is System.Security.SecurityException || e is UnauthorizedAccessException || e is System.IO.IOException) { }
            }
            try { return SteamLocator.FindJalopy(roots); }
            catch (Exception e) when (e is System.IO.IOException || e is UnauthorizedAccessException) { return new List<string>(); }
        }
    }
}
