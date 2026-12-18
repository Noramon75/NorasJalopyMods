namespace NorasJalopyMods
{
    // Pure rules of Border zone (docs/game/border.md), engine-free so the app-side tests can check
    // them: the zone box of a post and the states of a crossing. Horizontal only (x, z).
    //
    // The zone is a box aligned with the gate: along the driving direction n it reaches from
    // minAlong (behind the rear of a car standing at the window) to maxAlong (just past the
    // barrier), across it from minSide to maxSide (the lane between the booth and the fence).
    // Positions are measured from the gate: along is negative before it, side positive to the
    // left of the driving direction.
    internal static class BigBorderZoneRules
    {
        // Which edge a point lies beyond; None inside the box.
        public enum Edge { None, Near, Far, Side }

        // Idle: no check in progress. Checking: the guard's check runs (Director.isSatAtBorder rose
        // at this post). Released: the post opened the gate (borderCrossed rose). Done: the car
        // with the player seated in it left the box by the far edge. Returned: after Done, the car
        // or the player on foot is inside the box again; the next time the player on foot (or the
        // car, while he drives it) is outside, the post re-arms.
        public enum State { Idle, Checking, Released, Done, Returned }

        // Who left the box and so ended the crossing.
        public enum Who { None, Car, Player }

        // The point (x, z) in the zone's frame: along the driving direction from the gate (negative
        // before it) and to the side (the left of the driving direction positive).
        public static void Local(float x, float z, float px, float pz, float nx, float nz, out float along, out float side)
        {
            float dx = x - px, dz = z - pz;
            along = dx * nx + dz * nz;
            side = dz * nx - dx * nz;
        }

        // The edge a point in the zone's frame lies beyond. Before or beyond the box counts as the
        // near or far edge also when the point is off to the side as well.
        public static Edge Outside(float along, float side, float minAlong, float maxAlong, float minSide, float maxSide)
        {
            if (along < minAlong) { return Edge.Near; }
            if (along > maxAlong) { return Edge.Far; }
            if (side > maxSide || side < minSide) { return Edge.Side; }
            return Edge.None;
        }

        public static Edge Outside(float x, float z, float px, float pz, float nx, float nz, float minAlong, float maxAlong, float minSide, float maxSide)
        {
            float along, side;
            Local(x, z, px, pz, nx, nz, out along, out side);
            return Outside(along, side, minAlong, maxAlong, minSide, maxSide);
        }

        // The driving direction from the barrier's arm: the horizontal perpendicular of its axis
        // (ax, az), turned to the side the approach lies on (toGate: from the car or the window to
        // the gate). Without a usable axis false.
        public static bool DirectionFromArm(float ax, float az, float toGateX, float toGateZ, out float nx, out float nz)
        {
            float length = (float)System.Math.Sqrt(ax * ax + az * az);
            if (length < 0.01f) { nx = 0f; nz = 0f; return false; }
            nx = -az / length;
            nz = ax / length;
            if (nx * toGateX + nz * toGateZ < 0f) { nx = -nx; nz = -nz; }
            return true;
        }

        // The zone box of a post from its guard's window, in the frame (units): along from
        // backBehindWindow behind the window to farEdge beyond the gate, across from the window's
        // side (the booth's window plane is one edge) laneFromWindow into the lane, i.e. towards the
        // gate's side. A window within minWindowSide of the gate's line has no side to go from: the
        // box is then laneFromWindow wide and centred on the gate, and the result is false.
        public static bool ZoneBox(float windowAlong, float windowSide, float backBehindWindow, float farEdge, float laneFromWindow, float minWindowSide,
            out float minAlong, out float maxAlong, out float minSide, out float maxSide)
        {
            minAlong = windowAlong - backBehindWindow;
            maxAlong = farEdge;
            if (System.Math.Abs(windowSide) < minWindowSide)
            {
                minSide = -laneFromWindow / 2f;
                maxSide = laneFromWindow / 2f;
                return false;
            }
            if (windowSide > 0f) { minSide = windowSide - laneFromWindow; maxSide = windowSide; }
            else { minSide = windowSide; maxSide = windowSide + laneFromWindow; }
            return true;
        }

        // The box (minX..maxX, minZ..maxZ) lies wholly more than clearance before or beyond the
        // gate plane, so the barrier can close without touching it.
        public static bool ClearOfGate(float minX, float maxX, float minZ, float maxZ, float px, float pz, float nx, float nz, float clearance)
        {
            float nearest = BigBorderCloseBehindRules.NearestBeyond(minX, maxX, minZ, maxZ, px, pz, nx, nz);
            float farthest = -BigBorderCloseBehindRules.NearestBeyond(minX, maxX, minZ, maxZ, px, pz, -nx, -nz);
            return nearest > clearance || farthest < -clearance;
        }

        // One frame of a post's crossing. checkStarted: the guard's check runs at this post;
        // crossed: the post's borderCrossed; car: the edge the car's middle lies beyond; onFoot: the
        // player is out of the car, foot: the edge he lies beyond then. Returns the next state; who
        // and edge name what ended the crossing (the post re-arms, state Idle), else Who.None.
        public static State Next(State state, bool checkStarted, bool crossed, Edge car, bool onFoot, Edge foot, out Who who, out Edge edge)
        {
            who = Who.None;
            edge = Edge.None;
            switch (state)
            {
                case State.Idle:
                    return checkStarted && !crossed ? State.Checking : State.Idle;
                case State.Checking:
                    return crossed ? State.Released : State.Checking;
                case State.Released:
                    // Something else closed the post again (the game or another mod).
                    if (!crossed) { return State.Idle; }
                    if (car == Edge.Far && !onFoot) { return State.Done; }
                    // A car beyond the far edge without its driver waits for him; leaving towards
                    // where it came from or to the side ends the crossing.
                    if (car == Edge.Near || car == Edge.Side) { who = Who.Car; edge = car; return State.Idle; }
                    if (onFoot && foot != Edge.None) { who = Who.Player; edge = foot; return State.Idle; }
                    return State.Released;
                case State.Done:
                    if (!crossed) { return State.Idle; }
                    return car == Edge.None || (onFoot && foot == Edge.None) ? State.Returned : State.Done;
                case State.Returned:
                    if (!crossed) { return State.Idle; }
                    // Whoever is out and about leaves: the player on foot, else the car he drives.
                    if (onFoot ? foot == Edge.None : car == Edge.None) { return State.Returned; }
                    who = onFoot ? Who.Player : Who.Car;
                    edge = onFoot ? foot : car;
                    return State.Idle;
                default:
                    return State.Idle;
            }
        }
    }
}
