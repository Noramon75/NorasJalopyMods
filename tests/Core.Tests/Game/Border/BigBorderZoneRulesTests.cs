using static NorasJalopyMods.BigBorderZoneRules;

namespace NorasJalopyMods.Core.Tests
{
    // Border zone: the box around a post and the states of a crossing (BigBorderZoneRules).
    public class BigBorderZoneRulesTests
    {
        [Fact]
        public void Local_measures_along_the_driving_direction_and_to_its_left()
        {
            // Gate at (10, 20), driving towards +x: the left of the direction is +z.
            Local(15f, 23f, 10f, 20f, 1f, 0f, out float along, out float side);
            Assert.Equal(5f, along, 4);
            Assert.Equal(3f, side, 4);
            // Driving towards +z: the left is -x.
            Local(7f, 26f, 10f, 20f, 0f, 1f, out along, out side);
            Assert.Equal(6f, along, 4);
            Assert.Equal(3f, side, 4);
        }

        // A zone from 13 before the gate to 10 beyond it, across from -6 to 8 (the lane's middle is
        // 1 to the left of the gate).
        [Theory]
        [InlineData(0f, 0f, (int)Edge.None)]
        [InlineData(-13f, 8f, (int)Edge.None)]
        [InlineData(10f, -6f, (int)Edge.None)]
        [InlineData(-13.1f, 0f, (int)Edge.Near)]
        [InlineData(10.1f, 0f, (int)Edge.Far)]
        [InlineData(-5f, 8.1f, (int)Edge.Side)]
        [InlineData(-5f, -6.1f, (int)Edge.Side)]
        // Off a corner: before or beyond wins over the side.
        [InlineData(-20f, 40f, (int)Edge.Near)]
        [InlineData(20f, -40f, (int)Edge.Far)]
        public void Outside_names_the_edge_beyond_which_a_point_lies(float along, float side, int expected)
        {
            Assert.Equal((Edge)expected, Outside(along, side, -13f, 10f, -6f, 8f));
        }

        [Fact]
        public void Outside_of_a_world_point_uses_the_zone_frame()
        {
            float n = (float)System.Math.Sqrt(0.5);
            // Driving towards (1, 1) through a gate at the origin.
            Assert.Equal(Edge.None, Outside(-5f, -5f, 0f, 0f, n, n, -13f, 10f, -6f, 8f));
            Assert.Equal(Edge.Far, Outside(10f, 10f, 0f, 0f, n, n, -13f, 10f, -6f, 8f));
            // To the left of (1, 1) is (-1, 1).
            Assert.Equal(Edge.Side, Outside(-12f, 0f, 0f, 0f, n, n, -13f, 10f, -6f, 8f));
            Assert.Equal(Edge.None, Outside(-4f, 4f, 0f, 0f, n, n, -13f, 10f, -6f, 8f));
        }

        [Fact]
        public void The_zone_is_mirrored_for_a_post_driven_the_other_way()
        {
            // The same lane seen from the opposite direction: along and side change sign, so a
            // return post with the booth on the other side gets the mirrored box from its own frame.
            Local(3f, 4f, 0f, 0f, 0f, 1f, out float along, out float side);
            Local(3f, 4f, 0f, 0f, 0f, -1f, out float alongBack, out float sideBack);
            Assert.Equal(-along, alongBack, 4);
            Assert.Equal(-side, sideBack, 4);
        }

        [Theory]
        // The arm along +x: the direction is +z or -z, turned to where the approach comes from.
        [InlineData(1f, 0f, 0f, 5f, 0f, 1f)]
        [InlineData(1f, 0f, 0f, -5f, 0f, -1f)]
        [InlineData(-1f, 0f, 0f, 5f, 0f, 1f)]
        [InlineData(0f, 1f, 5f, 0f, 1f, 0f)]
        public void DirectionFromArm_is_the_perpendicular_turned_to_the_approach(float ax, float az, float toX, float toZ, float ex, float ez)
        {
            Assert.True(DirectionFromArm(ax, az, toX, toZ, out float nx, out float nz));
            Assert.Equal(ex, nx, 4);
            Assert.Equal(ez, nz, 4);
        }

        [Fact]
        public void DirectionFromArm_needs_a_horizontal_arm()
        {
            Assert.False(DirectionFromArm(0f, 0f, 1f, 1f, out _, out _));
        }

        [Fact]
        public void ZoneBox_of_the_onward_post_with_the_window_left_of_the_lane()
        {
            // A post with its window 3.2 m before the gate and 4.04 m left of it (units: 2.5 per m),
            // driving direction 180 degrees (0, -1): gate (-18.1, -685.6), window (-8.0, -677.6).
            Local(-8.0f, -677.6f, -18.1f, -685.6f, 0f, -1f, out float along, out float side);
            Assert.Equal(-8f, along, 3);
            Assert.Equal(10.1f, side, 3);
            Assert.True(ZoneBox(along, side, 4.5f, 3.75f, 11.25f, 1.25f, out float minAlong, out float maxAlong, out float minSide, out float maxSide));
            // Metres: back 5.0, front 1.5, right 0.5, left 4.0, each within 0.1.
            Assert.InRange(-minAlong / 2.5f, 4.9f, 5.1f);
            Assert.InRange(maxAlong / 2.5f, 1.4f, 1.6f);
            Assert.InRange(-minSide / 2.5f, 0.4f, 0.6f);
            Assert.InRange(maxSide / 2.5f, 3.9f, 4.1f);
        }

        [Fact]
        public void ZoneBox_of_a_window_on_the_right_mirrors_into_the_lane()
        {
            Assert.True(ZoneBox(-8f, -10f, 4.5f, 3.75f, 11.25f, 1.25f, out _, out _, out float minSide, out float maxSide));
            Assert.Equal(-10f, minSide, 4);
            Assert.Equal(1.25f, maxSide, 4);
        }

        [Fact]
        public void ZoneBox_without_a_window_side_is_centred_on_the_gate()
        {
            Assert.False(ZoneBox(-8f, 0.5f, 4.5f, 3.75f, 11.25f, 1.25f, out _, out _, out float minSide, out float maxSide));
            Assert.Equal(-5.625f, minSide, 4);
            Assert.Equal(5.625f, maxSide, 4);
        }

        [Theory]
        // Gate at z = 10, driving towards +z, clearance 10, a car 4 long and 2 wide.
        [InlineData(-4f, 0f, false)]    // its front within 10 before the gate
        [InlineData(-5f, -1f, true)]    // wholly more than 10 before
        [InlineData(8f, 12f, false)]    // in the gate
        [InlineData(20.5f, 24.5f, true)] // wholly more than 10 beyond
        [InlineData(19f, 23f, false)]
        public void ClearOfGate_only_when_the_whole_car_is_away_from_the_gate(float minZ, float maxZ, bool clear)
        {
            Assert.Equal(clear, ClearOfGate(-1f, 1f, minZ, maxZ, 0f, 10f, 0f, 1f, 10f));
        }

        static State Step(State state, bool checkStarted, bool crossed, Edge car, bool onFoot, Edge foot, out Who who, out Edge edge)
        {
            return Next(state, checkStarted, crossed, car, onFoot, foot, out who, out edge);
        }

        [Fact]
        public void Released_keeps_the_car_and_the_player_inside_the_box()
        {
            Assert.Equal(State.Released, Step(State.Released, false, true, Edge.None, false, Edge.None, out Who who, out _));
            Assert.Equal(Who.None, who);
            Assert.Equal(State.Released, Step(State.Released, false, true, Edge.None, true, Edge.None, out who, out _));
            Assert.Equal(Who.None, who);
        }

        [Fact]
        public void Released_passes_to_Done_when_the_car_leaves_forwards()
        {
            Assert.Equal(State.Done, Step(State.Released, false, true, Edge.Far, false, Edge.None, out Who who, out _));
            Assert.Equal(Who.None, who);
        }

        [Fact]
        public void A_normal_crossing_ends_in_Done_without_a_re_arm()
        {
            State s = Step(State.Idle, false, false, Edge.Near, false, Edge.None, out Who who, out _);
            Assert.Equal(State.Idle, s);
            s = Step(s, true, false, Edge.None, false, Edge.None, out who, out _);
            Assert.Equal(State.Checking, s);
            s = Step(s, true, true, Edge.None, false, Edge.None, out who, out _);
            Assert.Equal(State.Released, s);
            s = Step(s, false, true, Edge.None, false, Edge.None, out who, out _);
            Assert.Equal(State.Released, s);
            s = Step(s, false, true, Edge.Far, false, Edge.None, out who, out _);
            Assert.Equal(State.Done, s);
            Assert.Equal(Who.None, who);
            // Driving on, far away: nothing more.
            s = Step(s, false, true, Edge.Far, false, Edge.None, out who, out _);
            Assert.Equal(State.Done, s);
            Assert.Equal(Who.None, who);
        }

        [Fact]
        public void Checking_never_re_arms()
        {
            // The car is released with the gate shut when the wallet cannot pay the fine.
            Assert.Equal(State.Checking, Step(State.Checking, false, false, Edge.Near, true, Edge.Near, out Who who, out _));
            Assert.Equal(Who.None, who);
        }

        [Theory]
        [InlineData((int)Edge.Near)]
        [InlineData((int)Edge.Side)]
        public void Released_re_arms_when_the_car_leaves_backwards_or_to_the_side(int left)
        {
            var edge = (Edge)left;
            Assert.Equal(State.Idle, Step(State.Released, false, true, edge, false, Edge.None, out Who who, out Edge result));
            Assert.Equal(Who.Car, who);
            Assert.Equal(edge, result);
        }

        [Theory]
        [InlineData((int)Edge.Near)]
        [InlineData((int)Edge.Side)]
        [InlineData((int)Edge.Far)]
        public void Released_re_arms_when_the_player_on_foot_leaves_by_any_edge(int left)
        {
            var edge = (Edge)left;
            Assert.Equal(State.Idle, Step(State.Released, false, true, Edge.None, true, edge, out Who who, out Edge result));
            Assert.Equal(Who.Player, who);
            Assert.Equal(edge, result);
        }

        [Fact]
        public void Released_waits_while_the_car_is_beyond_without_its_driver_and_the_player_inside()
        {
            Assert.Equal(State.Released, Step(State.Released, false, true, Edge.Far, true, Edge.None, out Who who, out _));
            Assert.Equal(Who.None, who);
        }

        [Fact]
        public void Released_goes_back_to_Idle_when_the_post_was_closed_by_something_else()
        {
            Assert.Equal(State.Idle, Step(State.Released, false, false, Edge.None, false, Edge.None, out Who who, out _));
            Assert.Equal(Who.None, who);
        }

        [Fact]
        public void After_Done_walking_back_in_and_out_again_re_arms()
        {
            // The car stands beyond the far edge; the player gets out and walks back into the box.
            State s = Step(State.Done, false, true, Edge.Far, true, Edge.Far, out Who who, out _);
            Assert.Equal(State.Done, s);
            s = Step(s, false, true, Edge.Far, true, Edge.None, out who, out _);
            Assert.Equal(State.Returned, s);
            // Back across the rear edge: the post re-arms with the car locked out.
            s = Step(s, false, true, Edge.Far, true, Edge.Near, out who, out Edge left);
            Assert.Equal(State.Idle, s);
            Assert.Equal(Who.Player, who);
            Assert.Equal(Edge.Near, left);
        }

        [Fact]
        public void After_Done_driving_back_in_and_out_again_re_arms()
        {
            State s = Step(State.Done, false, true, Edge.None, false, Edge.None, out Who who, out _);
            Assert.Equal(State.Returned, s);
            s = Step(s, false, true, Edge.None, false, Edge.None, out who, out _);
            Assert.Equal(State.Returned, s);
            s = Step(s, false, true, Edge.Far, false, Edge.None, out who, out Edge left);
            Assert.Equal(State.Idle, s);
            Assert.Equal(Who.Car, who);
            Assert.Equal(Edge.Far, left);
        }

        [Fact]
        public void Returned_re_arms_when_the_player_walks_out_even_with_the_car_inside()
        {
            // Driven back into the box, the player gets out there and walks off to the side.
            State s = Step(State.Returned, false, true, Edge.None, true, Edge.None, out Who who, out _);
            Assert.Equal(State.Returned, s);
            s = Step(s, false, true, Edge.None, true, Edge.Side, out who, out Edge left);
            Assert.Equal(State.Idle, s);
            Assert.Equal(Who.Player, who);
            Assert.Equal(Edge.Side, left);
        }

        [Fact]
        public void Idle_starts_no_check_on_a_crossed_post()
        {
            Assert.Equal(State.Idle, Step(State.Idle, true, true, Edge.None, false, Edge.None, out _, out _));
        }
    }
}
