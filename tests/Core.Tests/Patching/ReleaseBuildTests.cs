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
    }
}
