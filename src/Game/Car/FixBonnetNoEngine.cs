namespace NorasJalopyMods
{
    // Fix: Error when closing the bonnet without an engine (key BonnetNoEngineFix).
    // CarLogic.BonnetClosed reads the condition of the installed engine to show the damage smoke
    // and does not check that there is one (BonnetOpen does): closing the bonnet of a car whose
    // engine was taken out throws a NullReferenceException (docs/game/car.md). With the fix the
    // method does nothing without an engine, there is no engine to show damage of.
    public static class FixBonnetNoEngine
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.BonnetNoEngineFix);

        // Prefix of CarLogic.BonnetClosed: true skips the method.
        public static bool NoEngine(CarLogic car)
        {
            if (!on.On || car == null) { return false; }
            CarPerformance performance = car.GetComponent(typeof(CarPerformance)) as CarPerformance;
            return performance != null && performance.installedEngine == null;
        }
    }
}
