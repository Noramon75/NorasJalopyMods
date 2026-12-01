namespace NorasJalopyMods
{
    // Catalog entry of GfxNoCarParticles, compiled into the app and the game (game side: Car/GfxNoCarParticles.cs).
    internal static class GfxNoCarParticlesInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.NoCarParticles, Name = "No particles from the car", Tab = ModTab.Graphics, Category = "Visuals",
            Description = "Removes your car's dust clouds on dirt roads, smoke on grass, tyre smoke when skidding, and exhaust smoke.",
            // Applies at the next scene: tyre smoke and exhaust are switched off at the start of the scene.
            Applies = ModApplies.NextScene,
        };
    }
}
