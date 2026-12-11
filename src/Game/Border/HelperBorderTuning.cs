namespace NorasJalopyMods
{
    // The tuning values of Hard mode's border control (the BigBorder* mods), kept in one place so
    // the strictness can be retuned without searching the code. Distances are in game units
    // (1 m = 2.5 units). The fields are static and not readonly: the debug console's
    // "world bordertune" changes them in the running game; the release build never does.
    public static class HelperBorderTuning
    {
        // Faster border barrier: seconds of the barrier's opening and closing tween (the game's 5).
        public static float BarrierSeconds = 3f;

        // Barrier closes behind the car: how far every part of the car must be beyond the gate
        // before the barrier closes (1 m).
        public static float CloseBehindMargin = 2.5f;

        // Ground search at the border: the radius around the post in which the guard finds loose
        // goods (50 m).
        public static float GroundSearchRadius = 125f;

        // Border zone: the box around a post, aligned with the gate (the driving direction through
        // it). It reaches ZoneNearEdge before the gate (30 m), ZoneFarEdge beyond it (4 m), and
        // ZoneHalfWidth to each side (10 m). Its corners stay inside GroundSearchRadius, so goods
        // fetched from beyond the ground search require leaving the zone.
        public static float ZoneNearEdge = 75f;
        public static float ZoneFarEdge = 10f;
        public static float ZoneHalfWidth = 25f;

        // Border zone: when a post re-arms, its barrier waits to close until every part of the car
        // is this far before or beyond the gate (one car length, 4 m), so it never closes onto it.
        public static float ZoneCloseClearance = 10f;

        // Border zone: how far around the post's trigger the car may be for the restart of a
        // re-armed check to find it still in the trigger (1 m).
        public static float ZoneTriggerSlack = 2.5f;
    }
}
