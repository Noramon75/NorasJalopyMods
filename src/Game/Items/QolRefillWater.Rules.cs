namespace NorasJalopyMods
{
    // Amounts of Refill water, without engine calls (tested outside Unity).
    internal static class QolRefillWaterRules
    {
        // A third of a bottle fills four units of a water tank (WaterSupplyRelay.Action).
        internal const int UnitsPerPortion = 4;

        // The units of one portion: a third of a bottle, or what is left or still fits.
        internal static int Portion(int left, int room)
        {
            int units = left < room ? left : room;
            return units >= UnitsPerPortion ? UnitsPerPortion : units < 0 ? 0 : units;
        }
    }
}
