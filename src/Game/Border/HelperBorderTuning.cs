namespace NorasJalopyMods
{
    // The tuning values of Hard mode's border control (the BigBorder* mods), kept in one place so
    // the strictness can be retuned without searching the code. Distances are in game units
    // (1 m = 2.5 units). The fields are static and not readonly: the debug console's
    // "world bordertune" changes them in the running game; the release build never does.
    public static class HelperBorderTuning
    {
        // Border barrier faster: seconds of the barrier's opening and closing tween (the game's 5).
        public static float BarrierSeconds = 3f;

        // Barrier closes behind the car: how far every part of the car must be beyond the gate
        // before the barrier closes (1 m).
        public static float CloseBehindMargin = 2.5f;

        // Border search includes the ground: the search box, a square aligned with the gate and centred
        // on the post. It reaches GroundSearchHalf from the post in every direction (30 m, so 60 m
        // by 60 m) and GroundSearchHalfHeight up and down (10 m).
        public static float GroundSearchHalf = 75f;
        public static float GroundSearchHalfHeight = 25f;

        // Border zone: the zone box of a post, the lane between the booth and the fence. Along the
        // driving direction it reaches from ZoneBackBehindWindow behind the guard's window (1.8 m,
        // so a car standing at it is inside) to ZoneFarEdge beyond the gate (1.5 m). Across it
        // starts at the window's side (the booth's window plane) and reaches ZoneLaneFromWindow
        // (4.5 m) into the lane, towards the gate's side. A window less than ZoneWindowSideMin
        // (0.5 m) from the gate's line has no side: the box is then ZoneLaneFromWindow wide and
        // centred on the gate.
        public static float ZoneBackBehindWindow = 4.5f;
        public static float ZoneFarEdge = 3.75f;
        public static float ZoneLaneFromWindow = 11.25f;
        public static float ZoneWindowSideMin = 1.25f;

        // Border zone: the lengths (3 m to 10 m) between which a measured barrier arm counts as the
        // arm, whose axis gives the post's driving direction.
        public static float ZoneArmMin = 7.5f;
        public static float ZoneArmMax = 25f;

        // Border zone: when a post re-arms, its barrier waits to close until every part of the car
        // is this far before or beyond the gate (1 m), so it never closes onto it.
        public static float ZoneCloseClearance = 2.5f;
    }
}
