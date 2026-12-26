using System;
using System.IO;
using System.Text;

namespace NorasJalopyMods.Core
{
    // Hard mode's pending reset on the app side: switching Hard mode on with Apply leaves a marker
    // next to mods.ini (AppPaths.HardModeResetFile), and the game resets the save at its next title
    // screen and deletes the marker (BigHardMode.Reset). Switching it off drops a pending reset; a
    // change between Hard and Hard+ keeps it as it is (BigHardModeRules.MarkerAction).
    public static class HardModeMarker
    {
        // Writes mods.ini and then updates the marker from the Hard mode value the file held before
        // to the new one; a failed mods.ini write throws before the marker is touched. The app
        // writes mods.ini only while the game is closed, so the marker never appears under a
        // running game.
        public static void SaveSettings(ModSettings settings, ModCatalog catalog, AppPaths paths)
        {
            string after = ValueOf(settings);
            string before = SavedLevel(paths, after);
            settings.Save(paths.ModSettingsFile, catalog);
            switch (BigHardModeRules.MarkerAction(before, after))
            {
                case BigHardModeRules.MarkerStep.Write:
                    Directory.CreateDirectory(paths.Root);
                    FileUtil.WriteAtomic(paths.HardModeResetFile, Encoding.UTF8.GetBytes(BigHardModeRules.FormatMarker(after)));
                    AppLog.Log(Level.Info, "Hard mode switched on: the save is reset at the next game start");
                    break;
                case BigHardModeRules.MarkerStep.Delete:
                    if (File.Exists(paths.HardModeResetFile))
                    {
                        File.Delete(paths.HardModeResetFile);
                        AppLog.Log(Level.Info, "Hard mode switched off: the pending reset was dropped");
                    }
                    break;
            }
        }

        // Whether saving after over before starts a reset (the status line after Apply).
        public static bool StartsReset(ModSettings before, ModSettings after) =>
            BigHardModeRules.MarkerAction(ValueOf(before), ValueOf(after)) == BigHardModeRules.MarkerStep.Write;

        // Whether a reset is pending.
        public static bool Pending(AppPaths paths) => File.Exists(paths.HardModeResetFile);

        static string ValueOf(ModSettings settings)
        {
            string value;
            return settings != null && settings.Choices.TryGetValue(ModKeys.HardMode, out value) ? value : "";
        }

        // The Hard mode value of mods.ini on disk. A file that cannot be read counts as holding the
        // new value, so it never starts a reset that may not have been asked for.
        static string SavedLevel(AppPaths paths, string after)
        {
            try
            {
                if (!File.Exists(paths.ModSettingsFile)) { return ""; }
                string value;
                return SettingsFormat.Parse(File.ReadAllLines(paths.ModSettingsFile)).TryGetValue(ModKeys.HardMode, out value) ? value : "";
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                AppLog.Log(Level.Warn, "Hard mode: mods.ini could not be read before writing (" + e.Message + ")");
                return after;
            }
        }
    }
}
