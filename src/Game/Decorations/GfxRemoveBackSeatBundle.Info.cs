namespace NorasJalopyMods
{
    // Catalog entry of GfxRemoveBackSeatBundle, compiled into the app and the game (game side: Decorations/GfxRemoveBackSeatBundle.cs).
    internal static class GfxRemoveBackSeatBundleInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.RemoveBackSeatBundle, Name = "Back seat bundle hidden", Tab = ModTab.Graphics, Category = "Decorations",
            Description = "Hides the covered bundle on the back seat.",
            // Applies at the next scene: a hidden bundle comes back only with the next scene.
            Applies = ModApplies.NextScene,
        };
    }
}
