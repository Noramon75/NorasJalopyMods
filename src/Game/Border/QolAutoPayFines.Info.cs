namespace NorasJalopyMods
{
    // Catalog entry of QolAutoPayFines, compiled into the app and the game (game side: Border/QolAutoPayFines.cs).
    internal static class QolAutoPayFinesInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.AutoPayFines, Name = "Border fines paid automatically", Tab = ModTab.QualityOfLife, Category = "Border",
            Description = "Automatically pays border fines when the wallet holds enough money.",
        };
    }
}
