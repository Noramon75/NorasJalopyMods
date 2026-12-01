namespace NorasJalopyMods
{
    // Close doors when driving off (docs/game/car.md), from the hook CarDrivingGo.
    public static class QolCloseDoors
    {
        internal static readonly ModSwitch closeDoors = new ModSwitch(ModKeys.CloseDoors);
    }
}
