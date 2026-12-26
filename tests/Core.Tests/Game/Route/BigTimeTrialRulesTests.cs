using System.Linq;
using Group = NorasJalopyMods.BigTimeTrialRules.Group;
using RecordFile = NorasJalopyMods.BigTimeTrialRules.RecordFile;
using Line = NorasJalopyMods.BigTimeTrialRules.Line;
using TownEdge = NorasJalopyMods.BigTimeTrialRules.TownEdge;
using TrialEvent = NorasJalopyMods.BigTimeTrialRules.TrialEvent;
using WearSample = NorasJalopyMods.BigTimeTrialRules.WearSample;

namespace NorasJalopyMods.Core.Tests
{
    public class BigTimeTrialRulesTests
    {
        static Group G(int from, int to, int segments = 3, int weather = 0, int road = 1, int traffic = 4)
        {
            return new Group { From = from, To = to, Segments = segments, Weather = weather, Road = road, Traffic = traffic };
        }

        [Fact]
        public void A_record_line_is_from_to_segments_time_weather_road_traffic()
        {
            var r = BigTimeTrialRules.ParseLine("0|1|3|123456|0|1|4");
            Assert.NotNull(r);
            Assert.Equal("0|1|3", r.Group.Key);
            Assert.Equal("0|1|4", r.Group.Conditions);
            Assert.Equal(123456, r.Ms);
            Assert.Equal("0|1|3|123456|0|1|4", r.Line);
        }

        [Theory]
        [InlineData("")]
        [InlineData("# a comment")]
        [InlineData("0|1|3|123456|0|1")]
        [InlineData("0|2|3|123456|0|1|4")]
        [InlineData("0|1|3|0|0|1|4")]
        [InlineData("0|1|3|-5|0|1|4")]
        [InlineData("0|1|3|12x|0|1|4")]
        [InlineData("6|7|3|1000|0|1|4")]
        [InlineData("1|0|3|1000|4|1|4")]
        [InlineData("1|0|3|1000|0|3|4")]
        [InlineData("1|0|3|1000|0|2|5")]
        public void Anything_else_is_no_record(string line)
        {
            Assert.Null(BigTimeTrialRules.ParseLine(line));
        }

        [Fact]
        public void A_traffic_density_never_saved_is_minus_one()
        {
            Assert.Equal(-1, BigTimeTrialRules.ParseLine("2|1|4|5000|3|2|-1").Group.Traffic);
        }

        [Fact]
        public void The_group_key_parses_back_with_or_without_the_run_conditions()
        {
            Group full = BigTimeTrialRules.ParseKey("5|4|6|2|0|3");
            Assert.Equal("5|4|6", full.Key);
            Assert.Equal("2|0|3", full.Conditions);
            Group bare = BigTimeTrialRules.ParseKey("5|4|6");
            Assert.True(bare.Same(G(5, 4, 6)));
            Assert.Equal("0|0|-1", bare.Conditions);
            Assert.Null(BigTimeTrialRules.ParseKey("5|4|6|2|0"));
            Assert.Null(BigTimeTrialRules.ParseKey("5|4"));
            Assert.Null(BigTimeTrialRules.ParseKey("5|5|6|2|0|3"));
            Assert.Null(BigTimeTrialRules.ParseKey(null));
        }

        [Fact]
        public void The_file_round_trips_with_its_header()
        {
            var file = RecordFile.Parse(null);
            Assert.True(file.Offer(G(0, 1), 90000));
            Assert.True(file.Offer(G(2, 1, 5, 3, 2, 0), 120000));
            string text = file.Text();
            Assert.StartsWith(BigTimeTrialRules.Header + "\r\n", text);
            var again = RecordFile.Parse(text);
            Assert.Equal(BigTimeTrialRules.FormatVersion, again.Version);
            Assert.Equal(new[] { "0|1|3|90000|0|1|4", "2|1|5|120000|3|2|0" }, again.Records.Select(r => r.Line));
            Assert.Equal(text, again.Text());
        }

        [Fact]
        public void A_slower_or_equal_time_leaves_the_record()
        {
            var file = RecordFile.Parse(BigTimeTrialRules.Header + "\n0|1|3|90000|0|1|4\n");
            Assert.False(file.Offer(G(0, 1), 90001));
            Assert.False(file.Offer(G(0, 1), 90000));
            Assert.Equal(90000, file.Best(G(0, 1)).Ms);
            Assert.True(file.Offer(G(0, 1), 89999));
            Assert.Equal(89999, file.Best(G(0, 1)).Ms);
            Assert.Single(file.Records);
        }

        [Fact]
        public void Groups_differ_in_from_to_and_length()
        {
            var file = RecordFile.Parse(null);
            file.Offer(G(0, 1), 1000);
            Assert.True(file.Offer(G(1, 0), 2000));
            Assert.True(file.Offer(G(0, 1, segments: 4), 2000));
            Assert.True(file.Offer(G(1, 2), 2000));
            Assert.Equal(4, file.Records.Count);
            Assert.Null(file.Best(G(3, 4)));
        }

        [Fact]
        public void Weather_road_and_traffic_make_no_group_of_their_own()
        {
            var file = RecordFile.Parse(null);
            file.Offer(G(0, 1), 1000);
            Assert.False(file.Offer(G(0, 1, weather: 1), 2000));
            Assert.False(file.Offer(G(0, 1, road: 2), 2000));
            Assert.False(file.Offer(G(0, 1, traffic: 0), 2000));
            Assert.True(file.Offer(G(0, 1, weather: 3, road: 2, traffic: 0), 900));
            Assert.Equal(new[] { "0|1|3|900|3|2|0" }, file.Records.Select(r => r.Line));
            Assert.Equal("3|2|0", file.Best(G(0, 1, weather: 0, road: 0, traffic: 4)).Group.Conditions);
        }

        [Fact]
        public void Of_several_lines_of_one_length_the_best_counts_and_a_new_record_keeps_one()
        {
            var file = RecordFile.Parse(BigTimeTrialRules.Header + "\n0|1|3|90000|0|1|4\n0|1|3|80000|2|0|1\n");
            BigTimeTrialRules.Record best = file.Best(G(0, 1));
            Assert.Equal(80000, best.Ms);
            Assert.Equal("2|0|1", best.Group.Conditions);
            Assert.True(file.Offer(G(0, 1, weather: 1, road: 0, traffic: 2), 70000));
            Assert.Equal(BigTimeTrialRules.Header + "\r\n0|1|3|70000|1|0|2\r\n", file.Text());
        }

        [Fact]
        public void Broken_lines_survive_a_write_in_their_place()
        {
            string text = BigTimeTrialRules.Header + "\r\n0|1|3|90000|0|1|4\r\nnot a record\r\n\r\n1|2|4|garbage|0|0|0\r\n";
            var file = RecordFile.Parse(text);
            Assert.True(file.Offer(G(0, 1), 80000));
            Assert.True(file.Offer(G(3, 2), 70000));
            Assert.Equal(BigTimeTrialRules.Header + "\r\n0|1|3|80000|0|1|4\r\nnot a record\r\n\r\n1|2|4|garbage|0|0|0\r\n3|2|3|70000|0|1|4\r\n", file.Text());
        }

        [Fact]
        public void A_file_without_header_gets_one_and_keeps_its_lines()
        {
            var file = RecordFile.Parse("0|1|3|90000|0|1|4\n");
            Assert.Equal(0, file.Version);
            Assert.True(file.Writable);
            Assert.Equal(BigTimeTrialRules.Header + "\r\n0|1|3|90000|0|1|4\r\n", file.Text());
        }

        [Fact]
        public void Set_takes_any_time_and_drops_duplicates_of_the_group()
        {
            var file = RecordFile.Parse(BigTimeTrialRules.Header + "\n0|1|3|90000|0|1|4\n0|1|3|80000|0|1|4\nx\n");
            Assert.Equal(80000, file.Best(G(0, 1)).Ms);
            file.Set(G(0, 1), 95000);
            Assert.Equal(BigTimeTrialRules.Header + "\r\n0|1|3|95000|0|1|4\r\nx\r\n", file.Text());
        }

        [Fact]
        public void A_newer_format_is_neither_read_nor_written()
        {
            var file = RecordFile.Parse("# Noras Jalopy Mods time trial records, format 2 (something new)\n0|1|3|90000|0|1|4\n");
            Assert.Equal(2, file.Version);
            Assert.False(file.Writable);
            Assert.Empty(file.Records);
            Assert.False(file.Offer(G(0, 1), 1000));
            Assert.Throws<System.InvalidOperationException>(() => file.Set(G(0, 1), 1000));
        }

        [Theory]
        [InlineData(0, "0:00.00")]
        [InlineData(9, "0:00.00")]
        [InlineData(1239, "0:01.23")]
        [InlineData(61005, "1:01.00")]
        [InlineData(3599999, "59:59.99")]
        [InlineData(3600000, "1:00:00.00")]
        [InlineData(36061230, "10:01:01.23")]
        public void Times_show_as_minutes_seconds_hundredths(long ms, string expected)
        {
            Assert.Equal(expected, BigTimeTrialRules.FormatTime(ms));
        }

        [Fact]
        public void A_leg_starts_when_it_leaves_its_town_and_ends_when_it_reaches_the_next()
        {
            foreach (var g in new[] { G(0, 1), G(1, 2), G(5, 6), G(6, 5), G(2, 1), G(1, 0) })
            {
                Assert.Equal(TrialEvent.LeftTown, BigTimeTrialRules.StartsAt(g));
                Assert.Equal(TrialEvent.EnteredTown, BigTimeTrialRules.EndsAt(g));
            }
        }

        // Outbound a leg runs from the start town's departure line to the destination's arrival
        // line, homebound from the arrival line to the departure line; Istanbul has only its
        // arrival line, Berlin keeps home's area.
        // Edges: 0 area, 1 arrival line, 2 departure line.
        [Theory]
        [InlineData(0, 1, 0, 1, 1)]
        [InlineData(1, 2, 2, 1, 1)]
        [InlineData(4, 5, 2, 1, 1)]
        [InlineData(5, 6, 2, 1, 1)]
        [InlineData(6, 5, 1, 2, -1)]
        [InlineData(3, 2, 1, 2, -1)]
        [InlineData(1, 0, 1, 0, -1)]
        public void Each_leg_uses_the_lines_of_its_direction(int from, int to, int start, int end, int direction)
        {
            var g = G(from, to);
            Assert.Equal((TownEdge)start, BigTimeTrialRules.StartEdge(g));
            Assert.Equal((TownEdge)end, BigTimeTrialRules.EndEdge(g));
            Assert.Equal(direction, BigTimeTrialRules.TravelDirection(g));
        }

        [Fact]
        public void Every_town_with_lines_has_its_departure_line_ahead_of_its_arrival_line()
        {
            for (int town = 1; town <= 5; town++)
            {
                var arrival = BigTimeTrialRules.ArrivalLines[town];
                var departure = BigTimeTrialRules.DepartureLines[town];
                Assert.True(departure.F > arrival.F + 100f, "town " + town);
                Assert.True(arrival.RMin < 0f && arrival.RMax > 0f && departure.RMin < 0f && departure.RMax > 0f, "town " + town);
            }
        }

        [Fact]
        public void Istanbul_has_only_an_arrival_line_past_the_bridge()
        {
            Assert.True(BigTimeTrialRules.HasLines(6));
            Assert.False(BigTimeTrialRules.HasDeparture(6));
            Assert.True(BigTimeTrialRules.HasDeparture(5));
            Assert.False(BigTimeTrialRules.HasLines(0));
            var arrival = BigTimeTrialRules.ArrivalLines[6];
            Assert.True(arrival.F > 1804.6f, "past the bridge deck");
            Assert.True(arrival.RMin < 0f && arrival.RMax > 0f);
        }

        [Fact]
        public void A_line_point_in_the_hub_frame_is_turned_half_round_and_halved()
        {
            float x, z;
            BigTimeTrialRules.HubLocal(10f, 200f, out x, out z);
            Assert.Equal(-5f, x);
            Assert.Equal(-100f, z);
        }

        // A line across the road from (-10, 0) to (10, 0): its forward side is +z.
        static readonly Line Across = new Line(-10f, 0f, 10f, 0f);

        [Fact]
        public void A_line_counts_a_crossing_with_its_direction()
        {
            Assert.Equal(1, BigTimeTrialRules.Crossing(Across, 0f, -1f, 0f, 1f));
            Assert.Equal(-1, BigTimeTrialRules.Crossing(Across, 3f, 2f, 2f, -2f));
        }

        [Fact]
        public void A_line_ignores_moves_beside_it_and_along_one_side()
        {
            Assert.Equal(0, BigTimeTrialRules.Crossing(Across, 15f, -1f, 15f, 1f));
            Assert.Equal(0, BigTimeTrialRules.Crossing(Across, -5f, 1f, 5f, 2f));
            Assert.Equal(0, BigTimeTrialRules.Crossing(Across, -5f, -2f, 5f, -1f));
        }

        [Fact]
        public void A_move_ending_on_the_line_counts_once()
        {
            Assert.Equal(1, BigTimeTrialRules.Crossing(Across, 0f, -1f, 0f, 0f));
            Assert.Equal(0, BigTimeTrialRules.Crossing(Across, 0f, 0f, 0f, 1f));
        }

        [Fact]
        public void A_jump_across_the_line_between_two_frames_counts()
        {
            Assert.Equal(1, BigTimeTrialRules.Crossing(Across, -2f, -30f, 2f, 30f));
            Assert.Equal(0, BigTimeTrialRules.Crossing(Across, 20f, -30f, 40f, 30f));
        }

        [Fact]
        public void A_turned_line_keeps_its_forward_side()
        {
            // The same line turned half round (a hub placed the other way): A and B swap sides, so its
            // forward side is -z.
            var turned = new Line(10f, 0f, -10f, 0f);
            Assert.Equal(-1, BigTimeTrialRules.Crossing(turned, 0f, -1f, 0f, 1f));
            float fx, fz;
            turned.Forward(out fx, out fz);
            Assert.Equal(0f, fx, 3);
            Assert.Equal(-1f, fz, 3);
        }

        // Every mod of the catalog is either blocking or allowed, so a new mod must be
        // classified before the tests pass.
        [Fact]
        public void Every_catalog_entry_is_classified_once()
        {
            var catalog = ModCatalog.Current.Mods.Select(m => m.Key).OrderBy(k => k).ToList();
            var classified = BigTimeTrialRules.BlockingKeys.Concat(BigTimeTrialRules.AllowedKeys).Concat(BigTimeTrialRules.RequiredKeys).ToList();
            Assert.Equal(classified.Count, classified.Distinct().Count());
            Assert.Equal(catalog, classified.OrderBy(k => k));
        }

        [Fact]
        public void The_blocking_mods_are_the_forbidden_list()
        {
            Assert.Equal(new[]
            {
                ModKeys.BatteryWhileEngineRuns, ModKeys.SlopeAssist, ModKeys.LessTipping, ModKeys.MinUphillSpeed, ModKeys.NoTipping, ModKeys.AutoRoute,
                ModKeys.NoWearParts, ModKeys.NoWearTyres, ModKeys.NoDrainFuelAndOil, ModKeys.NoDrainWater, ModKeys.NoDrainBattery, ModKeys.CarNeverDirty,
                ModKeys.HighAcceleration, ModKeys.NoAirTilt, ModKeys.InfiniteMoney,
                ModKeys.RepairKitUnlimited, ModKeys.TyreKitUnlimited, ModKeys.SuperRepairKit, ModKeys.TyreKitAlwaysRepairs, ModKeys.WeightlessItems,
                ModKeys.SpongeUnlimited, ModKeys.SuperCleaner, ModKeys.ScrapyardParts, ModKeys.WreckParts, ModKeys.FullCrates, ModKeys.MotelGuestMoney,
                ModKeys.OpenDoors, ModKeys.ScrapyardGate, ModKeys.NoIllegalGoods, ModKeys.NoKarma,
                ModKeys.WeatherNoSun, ModKeys.WeatherNoLightRain, ModKeys.WeatherNoHeavyRain, ModKeys.WeatherNoFog,
                ModKeys.RoadNoGood, ModKeys.RoadNoPoor, ModKeys.RoadNoBad, ModKeys.FixedTime,
            }, BigTimeTrialRules.BlockingKeys);
        }

        [Fact]
        public void The_allowed_cheats_and_the_required_oil_are_not_blocked()
        {
            string[] allowed = { ModKeys.ShopsBuyEverything, ModKeys.LaikaBerlin, ModKeys.NoBorderSearch, ModKeys.NoBorderFines, ModKeys.IgnoreStolenGoods, ModKeys.RealisticOil };
            Assert.All(allowed, k => Assert.DoesNotContain(k, BigTimeTrialRules.BlockingKeys));
            Assert.All(allowed, k => Assert.Contains(k, BigTimeTrialRules.AllowedKeys.Concat(BigTimeTrialRules.RequiredKeys)));
            Assert.All(BigTimeTrialRules.BlockingKeys, k => Assert.DoesNotContain(k, BigTimeTrialRules.AllowedKeys));
        }

        [Fact]
        public void Blocking_names_the_first_blocking_mod_that_is_on()
        {
            Assert.Null(BigTimeTrialRules.Blocking(k => k == ModKeys.LaikaBerlin));
            Assert.Equal(ModKeys.NoWearTyres, BigTimeTrialRules.Blocking(k => k == ModKeys.NoWearTyres || k == ModKeys.InfiniteMoney));
        }

        [Fact]
        public void A_missing_required_mod_is_named()
        {
            Assert.Equal(ModKeys.RealisticOil, BigTimeTrialRules.Missing(k => false));
            Assert.Null(BigTimeTrialRules.Missing(k => k == ModKeys.RealisticOil));
        }

        static WearSample S(float fuel, float parts, float tyres, params float[] values)
        {
            return new WearSample { Fuel = fuel, Parts = parts, Tyres = tyres, Values = values };
        }

        [Fact]
        public void A_rise_between_two_samples_is_found_beyond_float_noise()
        {
            Assert.False(BigTimeTrialRules.Rose(null, S(1, 1, 1, 5f, 2f)));
            Assert.False(BigTimeTrialRules.Rose(S(1, 1, 1, 5f, 2f), S(1, 1, 1, 4.9f, 2f)));
            Assert.False(BigTimeTrialRules.Rose(S(1, 1, 1, 5f, 2f), S(1, 1, 1, 5.00005f, 2f)));
            Assert.True(BigTimeTrialRules.Rose(S(1, 1, 1, 5f, 2f), S(1, 1, 1, 5f, 2.01f)));
        }

        [Fact]
        public void Each_category_with_something_to_lose_must_drop()
        {
            // Fuel, parts, and tyres all wear: plausible.
            Assert.False(BigTimeTrialRules.NoDrop(S(30f, 6f, 12f), S(29.8f, 5.95f, 11.98f)));
            // One of them stays: wear or drain is off.
            Assert.True(BigTimeTrialRules.NoDrop(S(30f, 6f, 12f), S(30f, 5.95f, 11.98f)));
            Assert.True(BigTimeTrialRules.NoDrop(S(30f, 6f, 12f), S(29.8f, 6f, 11.98f)));
            Assert.True(BigTimeTrialRules.NoDrop(S(30f, 6f, 12f), S(29.8f, 5.95f, 12f)));
            // An empty tank, broken parts, or no tyres have nothing to lose.
            Assert.False(BigTimeTrialRules.NoDrop(S(0f, 0f, -1f), S(0f, 0f, -1f)));
            Assert.False(BigTimeTrialRules.NoDrop(S(-1f, 6f, 12f), S(-1f, 5.9f, 11.9f)));
        }
    }
}
