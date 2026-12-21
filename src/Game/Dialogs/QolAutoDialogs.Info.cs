namespace NorasJalopyMods
{
    // Catalog entry of QolAutoDialogs, compiled into the app and the game (game side: Dialogs/QolAutoDialogs.cs).
    internal static class QolAutoDialogsInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.AutoDialogs, Name = "Dialogs continue by themselves", Tab = ModTab.QualityOfLife, Category = "Dialogs",
            Description = "A finished dialog line continues by itself after 5 seconds, as if you had clicked.",
            Applies = ModApplies.Now,
        };
    }
}
