namespace NorasJalopyMods
{
    // The float wear and consumption sites ("sub") of No Wear and No Drain
    // (Car/CheatNoWearAndDrain); the battery sites also serve Battery does not drain while the engine runs.
    public static class WearSites
    {
        public static float SubF(float value, float amount, int category)
        {
            if (!CheatNoWearAndDrain.On(category)) { return QolBatteryWhileEngineRuns.KeepWhileRunning(category, amount) ? value : value - amount; }
            CheatNoWearAndDrain.Report(category, amount != 0f);
            return value;
        }
    }
}
