using System;
using System.IO;
using System.Linq;
using NorasJalopyMods.Core;

namespace NorasJalopyMods.Windows.Tests
{
    // The copy of the game's Jalopy_Data/Managed folder with the original game 1.0 DLLs comes from
    // the environment variable NJM_GAME_MANAGED (the gate sets it); the tests that need it skip
    // without it. Pictures of the windows go to NJM_PICTURES when set. Everything the tests write
    // lies in temporary folders; the real game folder and %APPDATA%\NorasJalopyMods are never used.
    internal static class TestEnvironment
    {
        public static string GameManaged => Environment.GetEnvironmentVariable("NJM_GAME_MANAGED");
        public static string PictureDir => Environment.GetEnvironmentVariable("NJM_PICTURES");

        // The mod assembly as the app ships it (its build output, folder v1.0).
        public static string ModAssembly => Path.Combine(AppContext.BaseDirectory, PatchInfo.GameFilesFolder, PatchInfo.ModAssemblyFile);

        public static void RequireGame()
        {
            Assert.SkipUnless(OperatingSystem.IsWindows(), "needs Windows");
            string managed = GameManaged;
            Assert.SkipUnless(!string.IsNullOrEmpty(managed) && File.Exists(Path.Combine(managed, PatchInfo.GameDllName)), "NJM_GAME_MANAGED does not name a copy of Jalopy_Data/Managed");
            Assert.SkipUnless(Hashes.Sha256File(Path.Combine(managed, PatchInfo.GameDllName)) == PatchInfo.OriginalHash, "NJM_GAME_MANAGED does not hold the original game 1.0 DLL");
            Assert.True(File.Exists(ModAssembly), "mod assembly missing in the build output: " + ModAssembly);
        }
    }

    // A temporary folder, deleted at the end as far as no loaded assembly keeps a file in it open.
    internal sealed class TempDir : IDisposable
    {
        public TempDir() { Directory.CreateDirectory(Path); }
        public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "njm-wintest-" + Guid.NewGuid().ToString("N"));
        public string Sub(params string[] parts) => System.IO.Path.Combine(new[] { Path }.Concat(parts).ToArray());
        public void Dispose()
        {
            try { Directory.Delete(Path, true); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
        }

        // A game folder with Jalopy.exe and a copy of the game's DLLs in Jalopy_Data/Managed.
        public string MakeGame()
        {
            string game = Sub("steamapps", "common", "Jalopy");
            string managed = System.IO.Path.Combine(game, "Jalopy_Data", "Managed");
            Directory.CreateDirectory(managed);
            foreach (string dll in Directory.GetFiles(TestEnvironment.GameManaged, "*.dll")) { File.Copy(dll, System.IO.Path.Combine(managed, System.IO.Path.GetFileName(dll))); }
            File.WriteAllBytes(System.IO.Path.Combine(game, "Jalopy.exe"), new byte[] { 0x4d, 0x5a });
            return game;
        }
    }
}
