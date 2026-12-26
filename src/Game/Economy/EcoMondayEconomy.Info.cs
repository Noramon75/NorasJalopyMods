namespace NorasJalopyMods
{
    // Catalog entry of EcoMondayEconomy, compiled into the app and the game (game side: Economy/EcoMondayEconomy.cs).
    internal static class EcoMondayEconomyInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.MondayEconomy, Name = "Economy changes on Mondays", Tab = ModTab.Economy, Category = "Economy",
            Description = "The economy level changes every Monday, not every time the game starts at home.",
            Help = "The economy level decides which goods are scarce or cheap in which country. It changes when you sleep into a Monday, always to another level. Returning home through the pause menu and loading a save keep it.",
        };
    }
}
