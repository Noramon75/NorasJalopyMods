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

        [Theory]
        // Zone 75 before the gate, 10 beyond, 25 to each side.
        [InlineData(0f, 0f, (int)Edge.None)]
        [InlineData(-75f, 25f, (int)Edge.None)]
        [InlineData(10f, -25f, (int)Edge.None)]
        [InlineData(-75.1f, 0f, (int)Edge.Near)]
        [InlineData(10.1f, 0f, (int)Edge.Far)]
        [InlineData(-30f, 25.1f, (int)Edge.Side)]
        [InlineData(-30f, -25.1f, (int)Edge.Side)]
        // Off a corner: before or beyond wins over the side.
        [InlineData(-80f, 40f, (int)Edge.Near)]
        [InlineData(20f, -40f, (int)Edge.Far)]
        public void Outside_names_the_edge_beyond_which_a_point_lies(float along, float side, int expected)
        {
            Assert.Equal((Edge)expected, Outside(along, side, 75f, 10f, 25f));
        }

        [Fact]
        public void Outside_of_a_world_point_uses_the_zone_frame()
        {
            float n = (float)System.Math.Sqrt(0.5);
            // Driving towards (1, 1) through a gate at the origin.
            Assert.Equal(Edge.None, Outside(-20f, -20f, 0f, 0f, n, n, 75f, 10f, 25f));
            Assert.Equal(Edge.Far, Outside(10f, 10f, 0f, 0f, n, n, 75f, 10f, 25f));
            Assert.Equal(Edge.Side, Outside(-20f, 20f, 0f, 0f, n, n, 75f, 10f, 25f));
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
