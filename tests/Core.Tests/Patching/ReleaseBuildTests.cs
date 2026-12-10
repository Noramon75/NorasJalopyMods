using System.IO;
using System.Linq;
using Mono.Cecil;
using Xunit;

namespace NorasJalopyMods.Core.Tests
{
    public class ReleaseBuildTests
    {
        // The debug console is only for local test builds (-p:DevConsole=true); the build the gate
        // tests and the packages ship must not contain it.
        [Fact]
        public void The_mod_assembly_has_no_debug_console()
        {
            using var asm = AssemblyDefinition.ReadAssembly(TestData.ModAssembly);
            var names = asm.MainModule.Types.Select(t => t.FullName).ToList();
            Assert.DoesNotContain("NorasJalopyMods.DevConsole", names);
            Assert.DoesNotContain("NorasJalopyMods.DevCommands", names);
        }

        // The app takes the files it copies into the game from the folder of game 1.0
        // (PatchInfo.GameFilesFolder): the build output has the mod assembly of this build there, and
        // nothing of it beside the app.
        [Fact]
        public void The_app_build_has_the_game_files_in_the_folder_of_game_1_0()
        {
            Assert.SkipUnless(Directory.Exists(TestData.AppOutput), "app not built: " + TestData.AppOutput);
            string folder = Path.Combine(TestData.AppOutput, PatchInfo.GameFilesFolder);
            string mod = Path.Combine(folder, PatchInfo.ModAssemblyFile);
            Assert.True(File.Exists(mod), "missing: " + mod);
            Assert.Equal(File.ReadAllBytes(TestData.ModAssembly), File.ReadAllBytes(mod));
            Assert.False(File.Exists(Path.Combine(TestData.AppOutput, PatchInfo.ModAssemblyFile)));
            if (File.Exists(TestData.MonoRuntime))
            {
                Assert.Equal(PatchInfo.RuntimeMonoHash, Hashes.Sha256File(Path.Combine(folder, PatchInfo.RuntimePackageFolder, PatchInfo.MonoDllName)));
            }
        }
    }
}
