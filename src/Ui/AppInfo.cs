using NorasJalopyMods.Core;

namespace NorasJalopyMods.App
{
    // What the windows share: the title, the version, the settings folder, and the name of the mod assembly the app
    // installs (in PatchInfo.GameFilesFolder). The debug console build has its own settings folder and mod assembly
    // (NorasJalopyMods.csproj, DevConsole).
    internal static class AppInfo
    {
#if DEV_CONSOLE
        // The debug console build offers, reads, and writes the options that exist only there (the tab Debug).
        public const bool DevBuild = true;
        public const string ModAssemblySourceFile = "NorasJalopyMods.Game.dev.dll";
        const string DevMark = " [debug console]";
        public static AppPaths Paths => AppPaths.DebugConsole;
        // Only one instance runs per name (SingleInstance).
        public const string InstanceName = "NorasJalopyMods-dev";
#else
        public const bool DevBuild = false;
        public const string ModAssemblySourceFile = PatchInfo.ModAssemblyFile;
        const string DevMark = "";
        public static AppPaths Paths => AppPaths.Default;
        public const string InstanceName = "NorasJalopyMods";
#endif

        public static string Title => GameChoice.Title(DevMark);
        // "v2.5-prev (Build: 68)", shown at the row App Version of the tab App (the build only for a
        // -prev version or the debug console build).
        public static string Version => GameChoice.VersionLabel(typeof(AppInfo).Assembly, DevBuild);
    }
}
