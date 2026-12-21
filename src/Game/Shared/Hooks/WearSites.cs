namespace NorasJalopyMods
{
    // The float wear and consumption sites ("sub") of No Wear and No Drain
    // (Car/CheatNoWearAndDrain); the battery sites also serve Battery does not drain while the engine runs,
    // and Hard mode scales every amount that lowers the value (BigHardMode.WearFactor). Order: the
    // cheat's category keeps the value, then Battery does not drain while the engine runs, then the factor.
    public static class WearSites
    {
        public static float SubF(float value, float amount, int category)
        {
            if (!CheatNoWearAndDrain.On(category))
            {
                if (QolBatteryWhileEngineRuns.KeepWhileRunning(category, amount)) { return value; }
                return value - BigHardModeRules.ScaleWear(amount, BigHardMode.WearFactor, false);
            }
            CheatNoWearAndDrain.Report(category, amount != 0f);
            return value;
        }
    }
}
