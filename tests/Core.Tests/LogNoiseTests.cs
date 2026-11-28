namespace NorasJalopyMods.Core.Tests
{
    // Repeated game warnings left out of the mods' log files.
    public class LogNoiseTests
    {
        [Theory]
        [InlineData("Couldn't find a close node to the start point")]
        [InlineData("Couldn't find a close node to the end point")]
        [InlineData("Couldn't find close nodes to the start point or the end point")]
        [InlineData("CollisionMeshData couldn't be created because the mesh has been marked as non-accessible")]
        public void Path_search_warnings_are_noise(string message)
        {
            Assert.True(LogNoise.IsNoise(message));
        }

        [Theory]
        [InlineData("Failed to create agent because there is no valid NavMesh")]
        [InlineData("[NorasJalopyMods] mod acted: Border: route 1 chosen (5)")]
        [InlineData("")]
        [InlineData(null)]
        public void Other_lines_are_kept(string message)
        {
            Assert.False(LogNoise.IsNoise(message));
        }
    }
}
