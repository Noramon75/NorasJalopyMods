namespace NorasJalopyMods
{
    // Catalog entry of CheatNoAirTilt, compiled into the app and the game (game side: Driving/CheatNoAirTilt.cs).
    internal static class CheatNoAirTiltInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.NoAirTilt, Name = "Car does not tilt in mid-air", Tab = ModTab.Cheats, Category = "Driving",
            Description = "While no wheel touches the ground, the car cannot pitch or roll any further: it keeps the tilt of the take-off and does not tumble.",
            Applies = ModApplies.NextScene,
        };
    }
}
