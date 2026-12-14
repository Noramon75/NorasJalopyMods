namespace NorasJalopyMods
{
    // Prefix of BorderLogic.GuardArrivedAtBoot, which BootNavRelay calls whenever the search guard
    // walks into the trigger at the car's boot: Border zone ignores an arrival after the check is
    // over, otherwise Always searched at the border makes it the boot search.
    public static class BorderGuardArrived
    {
        // True: the game's method is skipped.
        public static bool Arrived(BorderLogic border)
        {
            if (BigBorderZone.IgnoreArrival(border)) { return true; }
            BigBorderAlwaysSearch.Arrived(border);
            return false;
        }
    }
}
