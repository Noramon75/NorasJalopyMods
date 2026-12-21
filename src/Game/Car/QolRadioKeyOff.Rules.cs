namespace NorasJalopyMods
{
    // The pure rule of Radio stays on with the engine off, which the tests check without Unity.
    internal static class QolRadioKeyOffRules
    {
        // Whether the radio stays on when the engine is turned off by the key: only while a battery is
        // installed and can power it (charge and condition above 0). The game lets the radio run on a
        // battery at charge 0 while the engine runs; with the engine off nothing would switch it off
        // again, because the game's own switch-off on a flat battery has already happened.
        public static bool KeepOn(bool batteryInstalled, float charge, float condition)
        {
            return batteryInstalled && charge > 0f && condition > 0f;
        }
    }
}
