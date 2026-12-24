namespace NorasJalopyMods
{
    // Catalog entry of QolStorageFromBack, compiled into the app and the game (game side: Home/QolStorageFromBack.cs).
    internal static class QolStorageFromBackInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.StorageFromBack, Name = "Home storage fills from the back", Tab = ModTab.QualityOfLife, Category = "Home",
            Description = "Fills the storage shelves from back to front.",
            Applies = ModApplies.NextScene,
        };
    }
}
