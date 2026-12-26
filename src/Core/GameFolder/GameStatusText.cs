using System;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace NorasJalopyMods.Core
{
    // The texts of the app's pages Game and App and of its status line: what the state of the game
    // folder and of the mod file means, and what Apply would change. Shared by both app UIs.
    public static class GameStatusText
    {
        // The value of "Game file".
        public static string GameFile(GameFolder game)
        {
            switch (game.State)
            {
                case DllState.Original: return game.MonoIsRuntime ? "original, but with the rebuilt Mono runtime; Restore original brings back the original one" : "original, no mods installed";
                case DllState.Patched: return game.MonoIsRuntime ? "mods installed (patched by this app version, with the rebuilt Mono runtime)" : "mods installed (patched by this app version)";
                case DllState.Modified: return "changed by another version of this app or another tool; Apply replaces it, Restore original brings back the original";
                default: return "not supported";
            }
        }

        // The value of "Backup".
        public static string Backup(AppPaths paths, GameFolder game)
        {
            string own = Path.Combine(paths.BackupDir(game.Dir), PatchInfo.GameDllName);
            if (game.OriginalSource == null) { return "no original found; Restore original is not possible"; }
            if (string.Equals(game.OriginalSource, own, StringComparison.OrdinalIgnoreCase)) { return AppPaths.Short(Path.GetDirectoryName(own)); }
            if (string.Equals(game.OriginalSource, game.DllPath, StringComparison.OrdinalIgnoreCase)) { return "none yet; the first Apply saves the original"; }
            return "original found at " + AppPaths.Short(game.OriginalSource) + "; the first Apply saves a copy";
        }

        // Whether the mod file in the game is byte for byte the one that came with the app.
        public static bool ModAssemblyCurrent(GameFolder game, string modAssemblySource)
        {
            try { return game.ModAssemblyPresent && Hashes.Sha256File(game.ModAssemblyPath) == Hashes.Sha256File(modAssemblySource); }
            catch (IOException) { return false; }
        }

        // "up to date" when byte for byte the same as this app's; otherwise "different version" with
        // the installed one in brackets (VersionText.OfFile: product version and, for a package build,
        // its build number; "2.x" when it cannot be read). The mod file of the debug console build is
        // marked as such in both.
        public static string ModFile(GameFolder game, string modAssemblySource)
        {
            if (!game.ModAssemblyPresent) { return "not installed"; }
            string installed = VersionText.Unknown;
            bool debug = false;
            try
            {
                FileVersionInfo info = FileVersionInfo.GetVersionInfo(game.ModAssemblyPath);
                installed = VersionText.OfFile(info.ProductVersion, info.FileVersion, info.Comments);
                debug = VersionText.IsDebug(info.Comments);
            }
            catch (IOException) { }
            if (ModAssemblyCurrent(game, modAssemblySource)) { return debug ? "up to date, " + VersionText.DebugDescription : "up to date"; }
            return "different version (" + installed + ")";
        }

        // What Apply would change in the game files or the mod selection, or null when the game
        // already matches the selection.
        public static string ModsPending(ModSettings current, ModSettings saved, GameFolder game, string modAssemblySource)
        {
            if (!current.SameAs(saved)) { return "Changes not applied yet."; }
            if (current.AnyMod && game.State != DllState.Patched) { return "The selected mods are not installed in the game."; }
            if (current.AnyMod && !ModAssemblyCurrent(game, modAssemblySource)) { return "The mod file in the game differs from this app's; Apply updates it."; }
            // Patched with all mods off is fine (Reset), as long as the mod file the hooks call is there.
            if (!current.AnyMod && game.State == DllState.Modified) { return "The game is modified although no mod is selected."; }
            if (!current.AnyMod && game.State == DllState.Patched && !ModAssemblyCurrent(game, modAssemblySource)) { return "The game is prepared for mods, but the mod file is missing or differs; Apply puts the original back."; }
            return null;
        }

        // For the app log: the mods set differently from the game, and the debug switches.
        public static string Selection(ModCatalog catalog, ModSettings s)
        {
            var active = catalog.Mods.Where(s.IsActive).Select(m => m.HasOptions ? m.Key + "=" + s.Choice(m) : m.Key).ToList();
            return active.Count + " mods" + (active.Count > 0 ? " (" + string.Join(", ", active) + ")" : "")
                + (s.DebugMessages ? ", debug messages" : "") + (s.MoreDetails ? ", more details" : "") + (s.TimeTrialAllowAll ? ", all mods allowed in Time trial" : "") + (s.HardModeAllowAll ? ", all mods allowed in Hard mode" : "");
        }
    }
}
