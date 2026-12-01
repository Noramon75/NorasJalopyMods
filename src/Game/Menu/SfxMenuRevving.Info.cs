namespace NorasJalopyMods
{
    // Catalog entry of SfxMenuRevving, compiled into the app and the game (game side: Menu/SfxMenuRevving.cs).
    internal static class SfxMenuRevvingInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.MenuRevving, Name = "Revving in the main menu", Tab = ModTab.Graphics, Category = "Sounds",
            Description = "The Laika in the main menu starts its engine and revs it now and then. It does not drive off.",
            // Applies at the next scene: acts on the title screen.
            Applies = ModApplies.NextScene,
        };
    }
}
