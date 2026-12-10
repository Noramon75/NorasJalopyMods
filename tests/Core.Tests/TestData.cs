using System;
using System.IO;
using System.Linq;
using System.Reflection;

namespace NorasJalopyMods.Core.Tests
{
    // Paths from the build (see the csproj) and temporary folders. Tests that need the original
    // game DLL skip when the local copy of Jalopy_Data/Managed (GameManaged) is missing.
    internal static class TestData
    {
        static string Metadata(string key) => typeof(TestData).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == key).Value;

        public static string GameManaged => Path.GetFullPath(Metadata("GameManaged"));
        public static string OriginalDll => Path.Combine(GameManaged, PatchInfo.GameDllName);
        public static string ModAssembly => Path.GetFullPath(Metadata("ModAssembly"));
        // The build output of the app (src/Ui), present when the app was built (the gate builds it).
        public static string AppOutput => Path.GetFullPath(Metadata("AppOutput"));
        // Local copies of save folders (SaveSamples), read only.
        public static string SaveSamples => Path.GetFullPath(Metadata("SaveSamples"));

        // A game folder of game 1.0 (GameFolder), for the reads of its data files; read only.
        public static string GameFolder => Path.GetFullPath(Metadata("GameFolder"));
        // The game's original Jalopy_Data/Mono/mono.dll and the rebuilt runtime (GameMono, MonoRuntime).
        public static string OriginalMono => Path.GetFullPath(Metadata("GameMono"));
        public static string MonoRuntime => Path.GetFullPath(Metadata("MonoRuntime"));

        // Both mono.dll files, or skip when a local copy is missing.
        public static (byte[] Original, byte[] Runtime) RequireMono()
        {
            Assert.SkipUnless(File.Exists(OriginalMono) && File.Exists(MonoRuntime), "mono.dll copies not available (GameMono, MonoRuntime)");
            byte[] original = File.ReadAllBytes(OriginalMono);
            byte[] runtime = File.ReadAllBytes(MonoRuntime);
            Assert.SkipUnless(Hashes.Sha256(original) == PatchInfo.OriginalMonoHash, "GameMono is not the original mono.dll of game 1.0");
            Assert.SkipUnless(Hashes.Sha256(runtime) == PatchInfo.RuntimeMonoHash, "MonoRuntime is not the expected rebuild");
            return (original, runtime);
        }

        public static byte[] RequireOriginal()
        {
            Assert.SkipUnless(File.Exists(OriginalDll), "original game DLL not available (GameManaged: " + GameManaged + ")");
            byte[] bytes = File.ReadAllBytes(OriginalDll);
            Assert.SkipUnless(Hashes.Sha256(bytes) == PatchInfo.OriginalHash, "GameManaged does not hold the original game 1.0 DLL");
            Assert.True(File.Exists(ModAssembly), "mod assembly not built: " + ModAssembly);
            return bytes;
        }
    }

    internal sealed class TempDir : IDisposable
    {
        public TempDir() { Directory.CreateDirectory(Path); }
        public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "njm-test-" + Guid.NewGuid().ToString("N"));
        public string Sub(params string[] parts) => System.IO.Path.Combine(new[] { Path }.Concat(parts).ToArray());
        public void Dispose() { try { Directory.Delete(Path, true); } catch (IOException) { } }

        // A minimal game folder: Jalopy.exe, Jalopy_Data/Managed/Assembly-UnityScript.dll and, when
        // given, Jalopy_Data/Mono/mono.dll.
        public string MakeGame(byte[] dll, string name = "Jalopy", byte[] mono = null)
        {
            string game = Sub("steamapps", "common", name);
            string managed = System.IO.Path.Combine(game, "Jalopy_Data", "Managed");
            Directory.CreateDirectory(managed);
            File.WriteAllBytes(System.IO.Path.Combine(game, "Jalopy.exe"), new byte[] { 0x4d, 0x5a });
            File.WriteAllBytes(System.IO.Path.Combine(managed, PatchInfo.GameDllName), dll);
            if (mono != null)
            {
                string monoDir = System.IO.Path.Combine(game, "Jalopy_Data", "Mono");
                Directory.CreateDirectory(monoDir);
                File.WriteAllBytes(System.IO.Path.Combine(monoDir, PatchInfo.MonoDllName), mono);
            }
            return game;
        }
    }
}
