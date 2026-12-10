using System;
using System.IO;

namespace NorasJalopyMods
{
    // The folder of every file the mods read or write at run time (mods.ini, keys.ini, logs, the
    // radio list, the time trial and Laika fan files, the debug console's files): the release
    // build uses %APPDATA%\NorasJalopyMods, the debug console build its subfolder "debug", so
    // test runs never touch the player's files (the app side is AppPaths).
    internal static class SettingsFolder
    {
        public static string Path
        {
            get
            {
                string dir = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), SettingsFormat.FolderName);
#if DEV_CONSOLE
                return System.IO.Path.Combine(dir, SettingsFormat.DebugFolderName);
#else
                return dir;
#endif
            }
        }

        public static string File(string name)
        {
            return System.IO.Path.Combine(Path, name);
        }
    }
}
