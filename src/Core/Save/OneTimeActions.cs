namespace NorasJalopyMods.Core
{
    // The one-time actions of the app: Port to city (CityPort).
    public static class OneTimeActions
    {
        // The reason they cannot be marked with these settings (Hard+ forbids returning home, so no
        // action may put the save at home or in a town), or null.
        public static string BlockedReason(ModSettings settings)
        {
            string value;
            if (settings == null || !settings.Choices.TryGetValue(ModKeys.HardMode, out value)) { return null; }
            return BigHardModeRules.OneTimeActionsAllowed(BigHardModeRules.LevelOf(value)) ? null : BigHardModeRules.OneTimeActionsBlocked;
        }
    }
}
