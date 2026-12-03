namespace NorasJalopyMods
{
    // Fix: Bootlegger achievement after a border fine (key BootleggerFineFix). When the guard does
    // not search, BorderLogic.NoSearch starts WineAchievementCheck (when wine is the banned good),
    // which counts the wine in the car on top of BorderLogic.bannedGoodsFound and unlocks the
    // achievement at 6 or more. The counters are reset only after that call. After a search that
    // found goods and a fine paid, NoSearch runs with the found count still in place, so the
    // goods the guard has just taken count as smuggled through the border (docs/game/border.md).
    // With the fix the found count is reset in front of the check.
    public static class FixBootleggerFine
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.BootleggerFineFix);

        // In front of StartCoroutine("WineAchievementCheck") in the coroutine NoSearch.
        public static void Reset(BorderLogic border)
        {
            if (on.On && border != null) { border.bannedGoodsFound = 0; }
        }
    }
}
