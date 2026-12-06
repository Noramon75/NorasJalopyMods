namespace NorasJalopyMods
{
    // Fix: Country trade statistics counted twice (key TradeTrackerFix). Shop.CheckAchievements adds
    // the value of a sale to the country's trade statistic (Director.csfrGoodTracker and the
    // others, shown on the statistics board and saved) and, when the Steam object exists, once
    // more in its Steam block for the countries 1 to 5 (not for Germany): those statistics grow by
    // twice the turnover (docs/game/economy.md). With the fix that second addition adds nothing.
    public static class FixTradeTracker
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.TradeTrackerFix);

        // The "add" of tracker + amount in the Steam block of Shop.CheckAchievements.
        public static float Add(float tracker, float amount)
        {
            return on.On ? tracker : tracker + amount;
        }
    }
}
