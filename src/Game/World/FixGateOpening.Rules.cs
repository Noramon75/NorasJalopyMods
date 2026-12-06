namespace NorasJalopyMods
{
    // Fix: Gate stops opening when hit: when a hit stops the gate's movement. Engine-free so the
    // app-side tests can check it.
    internal static class FixGateOpeningRules
    {
        // The game stops a gate's movement at every hit by anything but the player, whichever way the
        // gate moves. With the fix only a shop gate that is closing (Store.gateClosed) stops, which
        // keeps it from shutting on the hit object; every gate that is opening runs to its end. The
        // other gates (town, home, scrapyard) have no state that says so; they only open while the
        // player is near and are closed out of sight, so they never stop.
        public static bool Stops(bool shopGate, bool shopGateClosing)
        {
            return shopGate && shopGateClosing;
        }
    }
}
