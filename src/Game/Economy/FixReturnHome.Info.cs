namespace NorasJalopyMods
{
    // Catalog entry of FixReturnHome, compiled into the app and the game (game side: Economy/FixReturnHome.cs).
    internal static class FixReturnHomeInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.ReturnHomeFix, Name = "Fix: Returning home takes no time", Tab = ModTab.Fix, Category = "Economy", Group = FixGroup.Economy,
            Description = "Returning to Berlin from the pause menu takes days, and the economy changes with them: 1 day from Dresden and Czechoslovakia, 2 from Hungary and Yugoslavia, 3 from Bulgaria and Turkey.",
            // Acts at the next return home.
            Applies = ModApplies.Now,
        };
    }
}
