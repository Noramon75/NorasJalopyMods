namespace NorasJalopyMods
{
    // Catalog entry of FixReturnHome, compiled into the app and the game (game side: Economy/FixReturnHome.cs).
    internal static class FixReturnHomeInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.ReturnHomeFix, Name = "Fix: Returning home takes no time", Tab = ModTab.Fix, Category = "Economy", Group = FixGroup.Economy,
            Description = "Returning to Berlin from the pause menu lets days pass: half a day per town from Berlin, rounded up (Dresden and Czechoslovakia 1, Hungary and Yugoslavia 2, Bulgaria and Turkey 3). The town the player is in counts, or the destination of the road he is on. The economy changes follow the added days. The game counts no day, so the day counter and the economy stay as they were.",
            // Acts at the next return home.
            Applies = ModApplies.Now,
        };
    }
}
