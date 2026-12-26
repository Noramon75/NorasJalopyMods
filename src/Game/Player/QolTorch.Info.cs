namespace NorasJalopyMods
{
    // Catalog entry of QolTorch, compiled into the app and the game (game side: Player/QolTorch.cs).
    internal static class QolTorchInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.Torch, Name = "Torch", Tab = ModTab.QualityOfLife, Category = "Player",
            Description = "The F key switches a torch on and off when you are on foot. It needs no battery.",
            Help = "With Key bindings extended you can change the key in the game's options: Options > Gameplay > key input, then the KEYS button at the bottom left.",
            Applies = ModApplies.NextScene,
        };
    }
}
