using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace NorasJalopyMods.Core
{
    public enum DllState
    {
        // The original game 1.0 DLL.
        Original,
        // Patched by this app version.
        Patched,
        // Changed by another version of this app or another tool; the original can be recovered.
        Modified,
        // Unknown and no original available: not game 1.0, or a modified game without backup.
        Unsupported,
    }

    // A Jalopy installation and the state of its Assembly-UnityScript.dll.
    public sealed class GameFolder
    {
        GameFolder() { }

        public string Dir { get; private set; }
        public string ManagedDir => Path.Combine(Dir, "Jalopy_Data", "Managed");
        public string DllPath => Path.Combine(ManagedDir, PatchInfo.GameDllName);
        public string ExePath => Path.Combine(Dir, "Jalopy.exe");
        public string ModAssemblyPath => Path.Combine(ManagedDir, PatchInfo.ModAssemblyFile);
        public string MonoDllPath => Path.Combine(Dir, "Jalopy_Data", "Mono", PatchInfo.MonoDllName);
        public string DllHash { get; private set; }
        // SHA-256 of Jalopy_Data/Mono/mono.dll, or null when the file is missing.
        public string MonoHash { get; private set; }
        public bool MonoIsOriginal => MonoHash == PatchInfo.OriginalMonoHash;
        public bool MonoIsRuntime => MonoHash == PatchInfo.RuntimeMonoHash;
        public DllState State { get; private set; }
        // Where the original can be recovered from (backup, the DLL itself, a backup of an older tool), or null.
        public string OriginalSource { get; private set; }
        public bool ModAssemblyPresent => File.Exists(ModAssemblyPath);
        // The store build of the folder (Steam build and branch, or GOG build), or null.
        public string BuildInfo { get; private set; }

        public static bool LooksLikeGame(string dir) => File.Exists(Path.Combine(dir, "Jalopy_Data", "Managed", PatchInfo.GameDllName));

        // Accepts the game folder, Jalopy_Data, Jalopy_Data\Managed, or one of their files, and
        // returns the game folder, or null when none of them contains the game.
        public static string Normalize(string selected)
        {
            if (string.IsNullOrEmpty(selected)) { return null; }
            string dir = File.Exists(selected) ? Path.GetDirectoryName(Path.GetFullPath(selected)) : Path.GetFullPath(selected);
            for (int up = 0; up < 3 && !string.IsNullOrEmpty(dir); up++)
            {
                if (LooksLikeGame(dir)) { return dir.TrimEnd('\\', '/'); }
                dir = Path.GetDirectoryName(dir);
            }
            return null;
        }

        public static GameFolder Inspect(string dir, AppPaths paths)
        {
            var g = new GameFolder { Dir = dir };
            g.DllHash = Hashes.Sha256File(g.DllPath);
            g.MonoHash = File.Exists(g.MonoDllPath) ? Hashes.Sha256File(g.MonoDllPath) : null;
            g.BuildInfo = SteamLocator.BuildInfo(dir) ?? GogInfo.BuildInfo(dir);
            g.OriginalSource = OriginalCandidates(g, paths).FirstOrDefault(c => RecoverOriginal(c) != null);
            if (g.DllHash == PatchInfo.OriginalHash) { g.State = DllState.Original; }
            else if (g.DllHash == PatchInfo.PatchedHash) { g.State = DllState.Patched; }
            else if (g.OriginalSource != null) { g.State = DllState.Modified; }
            else { g.State = DllState.Unsupported; }
            return g;
        }

        // Backup of this build first, then that of the other build (release or debug console, same
        // game folder), then the DLL itself, then backups of older tools next to it
        // (Assembly-UnityScript.dll.<suffix>, e.g. ".jalopymod-original" of 1.x).
        static IEnumerable<string> OriginalCandidates(GameFolder g, AppPaths paths)
        {
            yield return Path.Combine(paths.BackupDir(g.Dir), PatchInfo.GameDllName);
            string other = paths.OtherBackupDir(g.Dir);
            if (other != null) { yield return Path.Combine(other, PatchInfo.GameDllName); }
            yield return g.DllPath;
            IEnumerable<string> siblings;
            try { siblings = Directory.GetFiles(g.ManagedDir, PatchInfo.GameDllName + ".*").OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToList(); }
            catch (IOException) { siblings = Enumerable.Empty<string>(); }
            foreach (string s in siblings) { yield return s; }
        }

        // The original bytes from a candidate file: the original itself, or the old No Wear byte
        // patch undone. Null when the file is neither.
        internal static byte[] RecoverOriginal(string file)
        {
            if (!File.Exists(file)) { return null; }
            byte[] bytes = File.ReadAllBytes(file);
            string hash = Hashes.Sha256(bytes);
            if (hash == PatchInfo.OriginalHash) { return bytes; }
            if (hash != PatchInfo.NoWearBytePatchHash) { return null; }
            foreach (var site in CheatNoWearAndDrainPatch.All)
            {
                if (bytes[site.FileOffset] != 0x26) { return null; }   // pop
                bytes[site.FileOffset] = (byte)site.OpCode;
            }
            return Hashes.Sha256(bytes) == PatchInfo.OriginalHash ? bytes : null;
        }

        public byte[] ReadOriginal()
        {
            byte[] bytes = OriginalSource == null ? null : RecoverOriginal(OriginalSource);
            if (bytes == null) { throw new InvalidOperationException("The original Assembly-UnityScript.dll of Jalopy 1.0 was not found."); }
            return bytes;
        }
    }
}
