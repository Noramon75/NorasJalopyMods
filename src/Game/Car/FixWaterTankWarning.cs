namespace NorasJalopyMods
{
    // Fix: Water tank wear warning (key WaterTankWarningFix). Each part's wear check
    // (EngineComponent.*DurabilityCalc) sorts its condition into red (0), orange (below 34 % of its
    // durability), and green, with the digital dash's symbol and the leak. The water tank's check
    // (WaterTankDurabilityCalc) takes 34 % and 67 % of its condition instead of its durability, so
    // a tank above 0 always counted as green: its orange warning, set by the dash's check at the
    // ignition, went back to green at the next wear update, and its leak stopped (docs/game/car.md).
    // With the fix the bands come from the durability, as for the other parts.
    public static class FixWaterTankWarning
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.WaterTankWarningFix);

        // Replaces "ldfld condition" in front of the 0.34 and 0.67 of WaterTankDurabilityCalc.
        public static float Base(EngineComponent tank)
        {
            return on.On ? tank.durability : tank.condition;
        }
    }
}
