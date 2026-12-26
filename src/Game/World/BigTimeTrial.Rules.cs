using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace NorasJalopyMods
{
    // Rules of BigTimeTrial, shared by the game side and the tests: the group of comparable legs,
    // the records file, the best-time update, the time format, the mods that block a record, the
    // start and end events per direction, and the wear and drain plausibility check.
    internal static class BigTimeTrialRules
    {
        internal const string FileName = "timetrial.txt";

        internal const int FormatVersion = 1;
        const string HeaderStart = "# Noras Jalopy Mods time trial records, format ";
        internal static readonly string Header = HeaderStart + FormatVersion + " (from|to|segments|time ms|weather|road|traffic)";

        // Towns by RouteGenerator.routeLevel: 0 Berlin .. 6 Istanbul.
        internal const int LastTown = 6;

        // A group of comparable legs: from and to as route levels (the direction follows from
        // them) and the length in segments; one record per group. Weather, road, and traffic
        // density, as the travel book and the options showed them when the route was chosen,
        // describe the run (the armed leg, or the run that set a record) and are stored with the
        // record, but never make a group of their own.
        internal sealed class Group
        {
            public int From, To, Segments, Weather, Road, Traffic;

            public bool Homebound { get { return To < From; } }

            // "from|to|segments": the group.
            public string Key
            {
                get { return Join(From, To, Segments); }
            }

            // "weather|road|traffic": the run's conditions.
            public string Conditions
            {
                get { return Join(Weather, Road, Traffic); }
            }

            public bool Valid
            {
                get
                {
                    return From >= 0 && From <= LastTown && To >= 0 && To <= LastTown && Math.Abs(From - To) == 1
                        && Segments >= 1 && Segments <= 99 && Weather >= 0 && Weather <= 3 && Road >= 0 && Road <= 2
                        && Traffic >= -1 && Traffic <= 4;
                }
            }

            // The same group: from, to, and length; the conditions do not count.
            public bool Same(Group other)
            {
                return other != null && From == other.From && To == other.To && Segments == other.Segments;
            }

            public override string ToString() { return Key; }
        }

        internal sealed class Record
        {
            public Group Group;
            public long Ms;

            // "from|to|segments|time ms|weather|road|traffic".
            public string Line
            {
                get { return Join(Group.From, Group.To, Group.Segments) + "|" + Ms.ToString(CultureInfo.InvariantCulture) + "|" + Join(Group.Weather, Group.Road, Group.Traffic); }
            }
        }

        static string Join(params int[] values)
        {
            var parts = new string[values.Length];
            for (int i = 0; i < values.Length; i++) { parts[i] = values[i].ToString(CultureInfo.InvariantCulture); }
            return string.Join("|", parts);
        }

        static bool Int(string s, out int value)
        {
            return int.TryParse(s.Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
        }

        // A group key as the debug console takes it, "from|to|segments" ("0|1|3"), optionally with
        // the run's conditions, "from|to|segments|weather|road|traffic" ("0|1|3|0|1|4"; without
        // them sun, good road, and traffic never saved); null when it is neither.
        internal static Group ParseKey(string key)
        {
            if (key == null) { return null; }
            string[] f = key.Split('|');
            if (f.Length != 3 && f.Length != 6) { return null; }
            var v = new int[] { 0, 0, 0, 0, 0, -1 };
            for (int i = 0; i < f.Length; i++) { if (!Int(f[i], out v[i])) { return null; } }
            var g = new Group { From = v[0], To = v[1], Segments = v[2], Weather = v[3], Road = v[4], Traffic = v[5] };
            return g.Valid ? g : null;
        }

        // One record line, or null for anything else (kept as it is by RecordFile).
        internal static Record ParseLine(string line)
        {
            if (line == null) { return null; }
            string[] f = line.Split('|');
            if (f.Length != 7) { return null; }
            int from, to, segments, weather, road, traffic;
            long ms;
            if (!Int(f[0], out from) || !Int(f[1], out to) || !Int(f[2], out segments) || !Int(f[4], out weather) || !Int(f[5], out road) || !Int(f[6], out traffic)) { return null; }
            if (!long.TryParse(f[3].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out ms) || ms <= 0) { return null; }
            var g = new Group { From = from, To = to, Segments = segments, Weather = weather, Road = road, Traffic = traffic };
            return g.Valid ? new Record { Group = g, Ms = ms } : null;
        }

        // The records file: a header with the format version, then one record per line. Lines that
        // are no record (broken, empty, comments, unknown) are kept as they are and written back in
        // their place. A file of a newer format is read for nothing and never written.
        internal sealed class RecordFile
        {
            sealed class Line
            {
                public string Raw;
                public Record Record;
            }

            readonly List<Line> lines = new List<Line>();

            // The header's format version; 0 when the file has no header (an empty or new file).
            public int Version { get; private set; }

            public bool Writable { get { return Version <= FormatVersion; } }

            public static RecordFile Parse(string text)
            {
                var file = new RecordFile();
                if (string.IsNullOrEmpty(text)) { return file; }
                string[] raw = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
                int count = raw.Length;
                // The newline after the last line is no line of its own.
                if (count > 0 && raw[count - 1].Length == 0) { count--; }
                int first = 0;
                if (count > 0 && raw[0].StartsWith(HeaderStart, StringComparison.Ordinal))
                {
                    string rest = raw[0].Substring(HeaderStart.Length);
                    int end = 0;
                    while (end < rest.Length && char.IsDigit(rest[end])) { end++; }
                    int version;
                    file.Version = end > 0 && int.TryParse(rest.Substring(0, end), NumberStyles.None, CultureInfo.InvariantCulture, out version) ? version : int.MaxValue;
                    first = 1;
                }
                bool known = file.Writable;
                for (int i = first; i < count; i++)
                {
                    file.lines.Add(new Line { Raw = raw[i], Record = known ? ParseLine(raw[i]) : null });
                }
                return file;
            }

            public IList<Record> Records
            {
                get
                {
                    var result = new List<Record>();
                    foreach (Line l in lines) { if (l.Record != null) { result.Add(l.Record); } }
                    return result;
                }
            }

            // The best time of the group, or null.
            public Record Best(Group group)
            {
                Record best = null;
                foreach (Line l in lines)
                {
                    if (l.Record != null && l.Record.Group.Same(group) && (best == null || l.Record.Ms < best.Ms)) { best = l.Record; }
                }
                return best;
            }

            // Takes the time when it beats the group's record (or the group has none) and says so.
            public bool Offer(Group group, long ms)
            {
                if (!Writable || group == null || !group.Valid || ms <= 0) { return false; }
                Record best = Best(group);
                if (best != null && best.Ms <= ms) { return false; }
                Set(group, ms);
                return true;
            }

            // Sets the group's record to the time and the run's conditions, better or not: the first
            // line of the group takes it, further lines of the same group are dropped; a new group is
            // appended.
            public void Set(Group group, long ms)
            {
                if (!Writable) { throw new InvalidOperationException("the records file has a newer format"); }
                var record = new Record { Group = group, Ms = ms };
                bool placed = false;
                for (int i = 0; i < lines.Count; i++)
                {
                    Line l = lines[i];
                    if (l.Record == null || !l.Record.Group.Same(group)) { continue; }
                    if (placed) { lines.RemoveAt(i); i--; continue; }
                    l.Record = record;
                    l.Raw = record.Line;
                    placed = true;
                }
                if (!placed) { lines.Add(new Line { Raw = record.Line, Record = record }); }
            }

            public string Text()
            {
                var sb = new StringBuilder();
                sb.Append(Header).Append("\r\n");
                foreach (Line l in lines) { sb.Append(l.Raw).Append("\r\n"); }
                return sb.ToString();
            }
        }

        // m:ss.cc, or h:mm:ss.cc from an hour on; hundredths cut off, not rounded, as a stopwatch
        // shows them.
        internal static string FormatTime(long ms)
        {
            if (ms < 0) { ms = 0; }
            long cs = ms / 10;
            long hundredths = cs % 100;
            long seconds = cs / 100 % 60;
            long minutes = cs / 6000 % 60;
            long hours = cs / 360000;
            var c = CultureInfo.InvariantCulture;
            if (hours > 0)
            {
                return hours.ToString(c) + ":" + minutes.ToString("00", c) + ":" + seconds.ToString("00", c) + "." + hundredths.ToString("00", c);
            }
            return minutes.ToString(c) + ":" + seconds.ToString("00", c) + "." + hundredths.ToString("00", c);
        }

        // A leg's clock starts when the car leaves the town of the night and stops when it reaches
        // the destination. Towns 1 to 6 have lines across their road (HasLines; Istanbul, the last
        // town, only its arrival line); Berlin uses the edge of home's ground area
        // (QolInfoText.TownArea).
        internal enum TrialEvent { LeftTown, EnteredTown }

        internal const int Istanbul = 6;

        internal static TrialEvent StartsAt(Group group) { return TrialEvent.LeftTown; }

        internal static TrialEvent EndsAt(Group group) { return TrialEvent.EnteredTown; }

        // Which edge of a town a leg uses: its line where the road from the previous town arrives,
        // its line toward the next town, or (Berlin) the ground area.
        internal enum TownEdge { Area, Arrival, Departure }

        // The start line: outbound the town's departure line (behind its border), homebound its
        // arrival line. The finish line: outbound the destination's arrival line, homebound its
        // departure line (before its border check). Either way the leg crosses both lines in its
        // own direction of travel (TravelDirection), and towns and border checks lie outside it.
        internal static TownEdge StartEdge(Group group)
        {
            if (!HasLines(group.From)) { return TownEdge.Area; }
            return group.Homebound ? TownEdge.Arrival : TownEdge.Departure;
        }

        internal static TownEdge EndEdge(Group group)
        {
            if (!HasLines(group.To)) { return TownEdge.Area; }
            return group.Homebound ? TownEdge.Departure : TownEdge.Arrival;
        }

        // +1 outbound (the hubs' forward direction), -1 homebound: the sign Crossing returns for a
        // crossing that counts.
        internal static int TravelDirection(Group group) { return group.Homebound ? -1 : 1; }

        internal static bool HasLines(int town) { return town >= 1 && town <= Istanbul; }

        // Istanbul is the end of the trip: no road leads on, so it has no departure line.
        internal static bool HasDeparture(int town) { return town >= 1 && town < Istanbul; }

        // A line across a hub's road, in the hub prefab's frame as the top-down renders of the hubs
        // measure it: F metres forward from the hub's start (where the road from the previous town
        // arrives; the outbound direction), from RMin to RMax metres to the right.
        internal struct LineSpec
        {
            public float F, RMin, RMax;
            public LineSpec(float f, float rMin, float rMax) { F = f; RMin = rMin; RMax = rMax; }
        }

        // Scene data of game 1.0 (the hub prefabs of RouteGenerator.destinationObjects*): the
        // arrival lines lie on the town gate (Hub_CitySpawn.gateObj; Dubrovnik's gate object stands
        // at the hub's start without a visible gate), the departure lines on the road behind the
        // border post: Dresden between the post and the end of the motorway, Sturovo at the start of
        // the bridge deck, Letenye about 40 m past the barrier, Dubrovnik where the fences on both
        // sides still stand, Malko Tarnovo where the post's two lanes have joined the narrow road.
        // Istanbul (TURK_3-3_Core) has no border and no gate on the motorway: its arrival line lies
        // past the Bosphorus bridge (the deck, Cube_1425, spans F 595 to 1805), shortly before the
        // junction where the looping ramps to the town leave the motorway (about F 2600), across
        // both carriageways only; the ramps run 100 m and more to either side. Index: town code (route level)
        // 1 to 6; Istanbul has no departure line (HasDeparture).
        internal static readonly LineSpec[] ArrivalLines =
        {
            default(LineSpec),
            new LineSpec(200.5f, -28f, 28f),
            new LineSpec(1.1f, -27f, 27f),
            new LineSpec(0f, -40f, 40f),
            new LineSpec(1f, -19f, 19f),
            new LineSpec(10f, -19f, 19f),
            new LineSpec(2428f, -38f, 38f),
        };

        internal static readonly LineSpec[] DepartureLines =
        {
            default(LineSpec),
            new LineSpec(728.8f, -22f, 22f),
            new LineSpec(240f, -20f, 20f),
            new LineSpec(463f, -20f, 20f),
            new LineSpec(698f, -20f, 20f),
            new LineSpec(541.5f, -16f, 16f),
        };

        // The hub prefabs' roots are scaled by 2 and turned half round: forward is local -z, right
        // local -x. A point of a LineSpec in the root's local coordinates.
        internal const float HubScale = 2f;

        internal static void HubLocal(float r, float f, out float x, out float z)
        {
            x = -r / HubScale;
            z = -f / HubScale;
        }

        internal static LineSpec Spec(int town, TownEdge edge)
        {
            return edge == TownEdge.Arrival ? ArrivalLines[town] : DepartureLines[town];
        }

        // A line in world x/z from A (its left end, RMin) to B (its right end, RMax).
        internal sealed class Line
        {
            public float Ax, Az, Bx, Bz;
            public Line(float ax, float az, float bx, float bz) { Ax = ax; Az = az; Bx = bx; Bz = bz; }

            // > 0 ahead of the line (the hub's forward side), < 0 behind it.
            public float Side(float x, float z) { return (Bx - Ax) * (z - Az) - (Bz - Az) * (x - Ax); }

            // The middle of the line and the unit vector toward its forward side.
            public void Middle(out float x, out float z) { x = (Ax + Bx) / 2f; z = (Az + Bz) / 2f; }

            public void Forward(out float x, out float z)
            {
                float len = (float)Math.Sqrt((Bx - Ax) * (Bx - Ax) + (Bz - Az) * (Bz - Az));
                x = len > 0f ? -(Bz - Az) / len : 0f;
                z = len > 0f ? (Bx - Ax) / len : 0f;
            }

            public float Length { get { return (float)Math.Sqrt((Bx - Ax) * (Bx - Ax) + (Bz - Az) * (Bz - Az)); } }
        }

        // The car moved from (x0, z0) to (x1, z1): +1 when it crossed the line toward its forward
        // side, -1 toward its back, 0 when it did not cross it between its ends. A move that ends on
        // the line counts; one that starts on it does not (it counted in the frame before).
        internal static int Crossing(Line line, float x0, float z0, float x1, float z1)
        {
            float s0 = line.Side(x0, z0), s1 = line.Side(x1, z1);
            int direction;
            if (s0 < 0f && s1 >= 0f) { direction = 1; }
            else if (s0 > 0f && s1 <= 0f) { direction = -1; }
            else { return 0; }
            // Where along the line the path crosses it: t from 0 (A) to 1 (B).
            float dx = x1 - x0, dz = z1 - z0;
            float ex = line.Bx - line.Ax, ez = line.Bz - line.Az;
            float denominator = ex * dz - ez * dx;
            if (denominator == 0f) { return 0; }
            float t = ((x0 - line.Ax) * dz - (z0 - line.Az) * dx) / denominator;
            return t >= 0f && t <= 1f ? direction : 0;
        }

        // Mods that are locked while Time trial is on (ModInfo.Locks): the QoL mods that make the
        // car faster or spare it breakdowns, every cheat of the groups Car, Driving, Items, Loot,
        // and World (the weather and road filters included, so every leg gets the game's own
        // weather and road), the cheats that give money, and Time of day fixed. A run then takes
        // the game's own rolls, so records of one group stay comparable; no record is taken while
        // one is on.
        internal static readonly string[] BlockingKeys =
        {
            ModKeys.BatteryWhileEngineRuns, ModKeys.SlopeAssist, ModKeys.LessTipping, ModKeys.MinUphillSpeed, ModKeys.NoTipping, ModKeys.AutoRoute,
            ModKeys.NoWearParts, ModKeys.NoWearTyres, ModKeys.NoDrainFuelAndOil, ModKeys.NoDrainWater, ModKeys.NoDrainBattery, ModKeys.CarNeverDirty,
            ModKeys.HighAcceleration, ModKeys.NoAirTilt,
            ModKeys.InfiniteMoney,
            ModKeys.RepairKitUnlimited, ModKeys.TyreKitUnlimited, ModKeys.SuperRepairKit, ModKeys.TyreKitAlwaysRepairs, ModKeys.WeightlessItems,
            ModKeys.SpongeUnlimited, ModKeys.SuperCleaner,
            ModKeys.ScrapyardParts, ModKeys.WreckParts, ModKeys.FullCrates,
            ModKeys.MotelGuestMoney,
            ModKeys.OpenDoors, ModKeys.ScrapyardGate, ModKeys.NoIllegalGoods, ModKeys.NoKarma,
            ModKeys.WeatherNoSun, ModKeys.WeatherNoLightRain, ModKeys.WeatherNoHeavyRain, ModKeys.WeatherNoFog,
            ModKeys.RoadNoGood, ModKeys.RoadNoPoor, ModKeys.RoadNoBad,
            ModKeys.FixedTime,
        };

        // The mod Time trial needs on (ModInfo.LockRequires): oil wears realistically, so a run
        // cannot be helped by the game's oil handling. A leg without it sets no record.
        internal static readonly string[] RequiredKeys = { ModKeys.RealisticOil };

        // Every other mod (and the required one): allowed. The clock runs only between the borders
        // (border mods), the rest changes shops, home, the menus, or what is shown and heard; the
        // fixes restore the intended behavior. A test keeps both lists complete, so a new mod has
        // to be classified here.
        internal static readonly string[] AllowedKeys =
        {
            ModKeys.TimeTrial, ModKeys.HardMode,
            // Usable only with Hard mode, which is never on together with Time trial.
            ModKeys.BorderAlwaysSearch, ModKeys.BorderGroundSearch, ModKeys.BorderBarrierSpeed, ModKeys.BorderCloseBehind, ModKeys.BorderZone, ModKeys.BorderBoxes,
            ModKeys.HardUnpaidCrowbar, ModKeys.HardUnpaidJack,
            ModKeys.PriceInfo, ModKeys.PriceBothValues, ModKeys.DoorIcons, ModKeys.TownMarkers, ModKeys.LootMarkers, ModKeys.ExtraButtons, ModKeys.RunInBackground, ModKeys.AutoLanguage, ModKeys.NoMinimize, ModKeys.StorageFromBack,
            ModKeys.LaikaBerlin, ModKeys.NoBorderSearch,
            ModKeys.NoBorderFines, ModKeys.MoneyCents, ModKeys.FuelPrice, ModKeys.PartPrices, ModKeys.NarrowTrade, ModKeys.MondayEconomy, ModKeys.LaikaFan, ModKeys.RepairedPartsValue,
            ModKeys.SilentAlarmClock, ModKeys.RemoveBackSeatBundle, ModKeys.HornNeverBreaks, ModKeys.HeadlightRepair, ModKeys.WipersNeverStick, ModKeys.DoorNeverSticks, ModKeys.NoWindowCracks, ModKeys.DurabilityDecimals, ModKeys.FuelDecimals, ModKeys.RefillPetrol, ModKeys.RefillWater,
            ModKeys.FuelWeightFix, ModKeys.TutorialOilFix, ModKeys.ItemStateSaveFix, ModKeys.InventorySlotsFix, ModKeys.ShopCounterFix,
            ModKeys.TyreSaveFix, ModKeys.FlickerOptionFix, ModKeys.CarburettorPuristFix, ModKeys.WaterTankWarningFix, ModKeys.BatteryWarningFix,
            ModKeys.BorderRoofSearchFix, ModKeys.RouteCratesFix, ModKeys.BorderWindowFix, ModKeys.StolenGoodsSaveFix, ModKeys.KeyInHandFix,
            ModKeys.UnpaidGoodsFix, ModKeys.FreeMouseFix, ModKeys.FordFenceFix, ModKeys.UncleShopStopFix, ModKeys.UncleSilentFix, ModKeys.UncleRoomDoorFix, ModKeys.MorningNewspaperFix, ModKeys.OddDigitsFix, ModKeys.ReturnedGoodsFix, ModKeys.EngineRemovedFix, ModKeys.BonnetNoEngineFix, ModKeys.CanOilMixFix, ModKeys.ThrottleFuelFix,
            ModKeys.BulkSellCashFix, ModKeys.WalletDelayFix, ModKeys.ParkedGripFix, ModKeys.BorderBasketUnpaidFix, ModKeys.BootleggerFineFix,
            ModKeys.TradeTrackerFix, ModKeys.NewGameSaveFix, ModKeys.RouteWeatherFix, ModKeys.LowTrafficFix, ModKeys.FuelLeakFix, ModKeys.PumpReleaseFix,
            ModKeys.PadItemSwitchFix, ModKeys.PadClickFix, ModKeys.EmptyCrateFix, ModKeys.GateOpeningFix, ModKeys.BootleggerRoofFix, ModKeys.UncleHomeFix, ModKeys.BerlinWallFix, ModKeys.EconomyState6Fix, ModKeys.BannedGoodsFix, ModKeys.MotelSignFix, ModKeys.UnpaidItemsFix, ModKeys.EmptyTankFix, ModKeys.TyreCleaningFix, ModKeys.MenuClickFix, ModKeys.MonitorChoiceFix, ModKeys.UncleHeadFix, ModKeys.UncleCrashFix, ModKeys.UncleStoryFix, ModKeys.ReturnHomeFix, ModKeys.BorderFineSpeechFix, ModKeys.BorderEverySlotFix,
            ModKeys.AutoDialogs, ModKeys.NoDialogsUncle, ModKeys.NoDialogsReception, ModKeys.NoDialogsGuests, ModKeys.NoDialogsBorder,
            ModKeys.NoDialogsShops, ModKeys.NoDialogsLaikaDealer,
            ModKeys.KeepCockpit, ModKeys.IgnoreStolenGoods, ModKeys.ViewDistance,
            ModKeys.NoCarParticles, ModKeys.CentredRouteMarks, ModKeys.ThirdPerson, ModKeys.CameraHud, ModKeys.LaikaDriver, ModKeys.UncleRidesAlong, ModKeys.MenuRevving,
            ModKeys.RadioMusic, ModKeys.RadioUncle, ModKeys.RadioKeyOff, ModKeys.JackOnBricks, ModKeys.PushTurned, ModKeys.PreCompile, ModKeys.WreckBootFix,
            ModKeys.MotelRoom, ModKeys.MotelNeighbours, ModKeys.StableMotelPrices, ModKeys.NewspaperLanguages,
            ModKeys.NoHandbrakeStoppie, ModKeys.OdometerFix, ModKeys.OdometerMapKm,
            ModKeys.LaikaAllExtras, ModKeys.LaikaMorePaints, ModKeys.NoDoubleExtras, ModKeys.AutoPassport, ModKeys.AutoPayFines,
            ModKeys.AutobahnTraffic, ModKeys.StuckTraffic, ModKeys.RouteInfo, ModKeys.RerollRoutes, ModKeys.InfoText, ModKeys.Weekdays,
            ModKeys.ShopTyres, ModKeys.ShopPetrolCans, ModKeys.ShopRepairKits, ModKeys.ShopTyreRepairKits, ModKeys.ShopWater, ModKeys.ShopOil,
            ModKeys.ShopTradeGoods, ModKeys.ShopsBuyEverything, ModKeys.CloseBootAndBonnet, ModKeys.CloseDoors, ModKeys.InsertKey,
            ModKeys.KeepItemsInCar, ModKeys.Torch, ModKeys.PaintWholeCar, ModKeys.BasketCollects, ModKeys.AutoIgnition, ModKeys.CloseMapAfterRoute,
            ModKeys.BorderDriveOn,
        };

        // The first required mod that is off, or null.
        internal static string Missing(Func<string, bool> isOn)
        {
            foreach (string key in RequiredKeys) { if (!isOn(key)) { return key; } }
            return null;
        }

        // The first blocking mod that is on, or null.
        internal static string Blocking(Func<string, bool> isOn)
        {
            foreach (string key in BlockingKeys) { if (isOn(key)) { return key; } }
            return null;
        }

        // The plausibility check of wear and drain. In game 1.0 fuel, engine wear, and tyre
        // wear all go with the speed (CarControleScript.Update: currentSpeed / (R * 100) litres per
        // second; EngineComponent.*DurabilityLossCalc: currentSpeed * 0.0001 per second for the
        // carburettor and the air filter, less for the engine block; TyreDurabilityLossCalc only
        // above 5 km/h), so a standing car loses nothing and the window counts only while the car
        // drives at MinSpeed or more on the road.
        internal const int WindowSamples = 20;
        internal const float SampleSeconds = 0.5f;
        internal const float MinSpeed = 20f;
        // Smallest drop that counts over the window: at 20 km/h the slowest category (a hard tyre in
        // heavy rain) loses about 0.002 in 10 s, fuel and the carburettor ten times that.
        internal const float MinDrop = 0.0001f;
        // A rise between two samples beyond this is no float noise.
        internal const float RiseTolerance = 0.0001f;
        internal const string WearMessage = "It seems like wear and/or drain are disabled";

        // One sample of the car: fuel in the tank (-1 without a tank), the summed condition of the
        // parts that wear while driving (carburettor, air filter, engine block; -1 without any)
        // and of the tyres (-1 without any), and every value that must not rise while driving
        // (fuel, oil mix, water, battery charge, each part's and tyre's condition). Values are taken
        // at 0 or above: the game lets a condition go below 0 for a frame and then sets it to 0.
        internal sealed class WearSample
        {
            public float Fuel = -1f;
            public float Parts = -1f;
            public float Tyres = -1f;
            public float[] Values = new float[0];
        }

        // A value rose from one sample to the next.
        internal static bool Rose(WearSample before, WearSample after)
        {
            if (before == null || after == null || before.Values.Length != after.Values.Length) { return false; }
            for (int i = 0; i < before.Values.Length; i++)
            {
                if (after.Values[i] > before.Values[i] + RiseTolerance) { return true; }
            }
            return false;
        }

        // A category that had something to lose at the window's start lost nothing by its end.
        internal static bool NoDrop(WearSample first, WearSample last)
        {
            return Stuck(first.Fuel, last.Fuel) || Stuck(first.Parts, last.Parts) || Stuck(first.Tyres, last.Tyres);
        }

        static bool Stuck(float first, float last)
        {
            return first > MinDrop && last > first - MinDrop;
        }

        // The record line under each route of the travel book. Lengths are in the route text's
        // local units. Scene data of game 1.0 (the book's MapHolder): the route texts stand 80
        // units apart (0.04 at their scale 0.0005), each with its distance line 25.8 units and its
        // icon row (stop-off, weather, road: 64 px sprites at 100 px per unit, scale 40, so 25.6
        // units high) 53.5 units below its pivot, from x 44 (stop-off) to x 98 (road); the town
        // heading stands 36.6 units above route 1, the Return and direction texts 122 units below
        // route 3. The fields are tunable from the debug console.
        internal static class Book
        {
            internal const float RouteSpacing = 80f;
            // Route 2 moves down by this much and route 3 by twice as much while the line is shown;
            // route 1 stays, since the town heading right above it leaves no room to move it up.
            internal static float Shift = 12f;
            // The row's centre below the route text's pivot: under the game's icon row (its lower
            // edge at -66.3) with a small gap.
            internal static float LineY = -79f;
            // Icon height (the game's are 25.6) and the stopwatch's centre x (the stop-off icon's).
            internal static float IconSize = 19f;
            internal static float StartX = 44f;
            internal static float Gap = 2.5f;
            // The traffic icon is drawn larger than the others, so its digit stays readable.
            internal static float TrafficScale = 1.35f;
            // Character size of the line's texts (the distance line has 10).
            internal static float TextSize = 8f;
            // The time's column at TextSize, as wide as "999:99.99": the opening parenthesis and the
            // icons stand at a fixed place behind it, whatever the time.
            internal static float TimeColumn = 46f;

            internal const string NoRecord = "--:--.--";

            // The time, or "--:--.--" without a record (the line then shows no parentheses and no icons).
            internal static string TimeText(Record best)
            {
                return best == null ? NoRecord : FormatTime(best.Ms);
            }

            internal const string OpenText = "(";
            internal const string CloseText = ")";

            // The density shown in the traffic icon: never saved counts as 2, as the options show it.
            internal static int TrafficDigit(int traffic)
            {
                return traffic < 0 || traffic > 9 ? 2 : traffic;
            }

            // A text's width when its mesh gives none: a handwriting font's average advance.
            internal static float EstimateWidth(string text, float characterSize)
            {
                return text == null ? 0f : text.Length * characterSize * 0.8f;
            }

            // The local y of route n (1..3) against the scene's: route 1 up, route 3 down.
            internal static float RouteOffset(int route)
            {
                return route == 2 ? -Shift : route == 3 ? -2f * Shift : 0f;
            }

            // Where the line's parts go, from left to right: stopwatch, time text, opening text,
            // weather, road, traffic, closing text. Icons by their centre; texts by their pivot, from
            // their extent against the pivot (min x, max x, centre y). The opening text stands at a
            // fixed place behind the time's column (TimeColumn). Without a road icon (the game shows
            // none for a good road) the traffic icon follows the weather icon directly.
            internal sealed class Layout
            {
                public float Watch, TimeX, TimeY, OpenX, OpenY, Weather, Road, Traffic, CloseX, CloseY, Y;
            }

            internal static Layout Place(float timeMin, float timeMidY, float openMin, float openMax, float openMidY, float closeMin, float closeMidY, bool road)
            {
                return Place(StartX, LineY, timeMin, timeMidY, openMin, openMax, openMidY, closeMin, closeMidY, road);
            }

            // The same line with the stopwatch's centre at (startX, y): the records pages' rows.
            internal static Layout Place(float startX, float y, float timeMin, float timeMidY, float openMin, float openMax, float openMidY, float closeMin, float closeMidY, bool road)
            {
                var l = new Layout { Y = y, Watch = startX };
                float half = IconSize / 2f, trafficHalf = half * TrafficScale;
                float left = startX + half + Gap;
                l.TimeX = left - timeMin;
                l.TimeY = y - timeMidY;
                float open = left + TimeColumn * TextSize / 8f + Gap;
                l.OpenX = open - openMin;
                l.OpenY = y - openMidY;
                l.Weather = open + (openMax - openMin) + Gap + half;
                l.Road = road ? l.Weather + IconSize + Gap : l.Weather;
                l.Traffic = l.Road + half + Gap + trafficHalf;
                l.CloseX = l.Traffic + trafficHalf + Gap - closeMin;
                l.CloseY = y - closeMidY;
                return l;
            }
        }

        // The records pages of the travel book: one spread per leg between the stats spread and the
        // stamps spread, the outbound direction on the left page and the homebound one on the
        // right; on each page one row per length with the best time.
        internal static class Pages
        {
            // Spread 1 is Berlin - Dresden, spread 6 Malko Tarnovo - Istanbul.
            internal const int Spreads = LastTown;
            // The lengths the game rolls (RouteGenerator.RouteDistances: 3 to 6 segments); every
            // page lists all of them, and any other length that has a record.
            internal const int MinSegments = 3;
            internal const int MaxSegments = 6;
            internal const int KmPerSegment = 70;

            // The leg of a page: spread n joins town n - 1 and town n; the left page goes out,
            // the right page comes home.
            internal static void Leg(int spread, bool right, out int from, out int to)
            {
                from = right ? spread : spread - 1;
                to = right ? spread - 1 : spread;
            }

            internal static string Title(int from, int to)
            {
                return InfoStrings.Town(from) + " > " + InfoStrings.Town(to);
            }

            internal static int Km(int segments) { return segments * KmPerSegment; }

            // The layout, in the units of the book's stats texts (the pages copy the transform of
            // their parent under MapHolder; x to the right, y up, z away from the reader). Each page
            // is curved: its profile is z over x through the points below (the stats texts' and the
            // stamps' places), and every text and icon stands Lift in front of it, turned along it.
            internal static float[] LeftX = { 20f, 175f, 330f };
            internal static float[] LeftZ = { -19f, -22f, -26f };
            internal static float[] RightX = { 438f, 522f, 715f };
            internal static float[] RightZ = { 26.7f, 0f, -32.8f };
            internal static float Lift = 2f;
            // The left edge of the title and of the length column.
            internal static float LeftStart = 27f;
            internal static float RightStart = 438f;
            internal static float TitleY = -17f;
            internal static float TitleSize = 14f;
            // The centre of the first row and the distance between rows (the stats' rows are 27 to 29 apart).
            internal static float FirstRowY = -70f;
            internal static float RowPitch = 28f;
            // Between the widest length text and the stopwatch.
            internal static float LengthGap = 8f;

            // z of the page at x: straight between the points, continued beyond the outer ones.
            internal static float Z(float[] xs, float[] zs, float x)
            {
                int i = Segment(xs, x);
                return zs[i] + (zs[i + 1] - zs[i]) * (x - xs[i]) / (xs[i + 1] - xs[i]);
            }

            // The turn about the up axis (degrees) that lays a text's x axis along the page at x:
            // a turn by a points x to (cos a, 0, -sin a).
            internal static float Angle(float[] xs, float[] zs, float x)
            {
                int i = Segment(xs, x);
                double slope = (zs[i + 1] - zs[i]) / (xs[i + 1] - xs[i]);
                return (float)(-Math.Atan(slope) * 180.0 / Math.PI);
            }

            static int Segment(float[] xs, float x)
            {
                int i = 0;
                while (i < xs.Length - 2 && x > xs[i + 1]) { i++; }
                return i;
            }

            internal sealed class Row
            {
                public int Segments;
                // The best time of the length, or null.
                public Record Best;
            }

            // The rows of one direction, shortest first.
            internal static List<Row> Rows(IList<Record> records, int from, int to)
            {
                var bySegments = new SortedDictionary<int, Row>();
                for (int s = MinSegments; s <= MaxSegments; s++) { bySegments[s] = new Row { Segments = s }; }
                if (records != null)
                {
                    foreach (Record r in records)
                    {
                        if (r == null || r.Group.From != from || r.Group.To != to) { continue; }
                        Row row;
                        if (!bySegments.TryGetValue(r.Group.Segments, out row)) { row = bySegments[r.Group.Segments] = new Row { Segments = r.Group.Segments }; }
                        if (row.Best == null || r.Ms < row.Best.Ms) { row.Best = r; }
                    }
                }
                return new List<Row>(bySegments.Values);
            }

            // What a click on a page corner does. The book's own spreads are pageNumber 0 (routes),
            // 1 (stats), and 2 (stamps); the records spreads keep pageNumber 2 (the leaf lies as on
            // the stamps spread) and are counted in spread: 0 outside them, 1 to Spreads on them,
            // Spreads + 1 on the stamps spread reached through them.
            internal enum Turn
            {
                // The game's own turn runs.
                Game,
                // Nothing happens (no spread further right).
                None,
                // Stats to the first records spread.
                FromStats,
                // One records spread further.
                Next,
                // The last records spread to the stamps.
                ToStamps,
                // The stamps back to the last records spread.
                FromStamps,
                // One records spread back.
                Previous,
                // The first records spread back to the stats: the game's own turn back from the
                // stamps spread, after the records are hidden.
                ToStats,
            }

            internal static Turn Decide(int pageNumber, int spread, bool right, out int next)
            {
                next = 0;
                if (pageNumber <= 0) { return Turn.Game; }
                if (pageNumber == 1)
                {
                    if (!right) { return Turn.Game; }
                    next = 1;
                    return Turn.FromStats;
                }
                if (spread <= 0 || spread > Spreads + 1) { return Turn.Game; }
                if (spread == Spreads + 1)
                {
                    if (right) { next = spread; return Turn.None; }
                    next = Spreads;
                    return Turn.FromStamps;
                }
                if (right)
                {
                    next = spread + 1;
                    return spread == Spreads ? Turn.ToStamps : Turn.Next;
                }
                if (spread == 1) { return Turn.ToStats; }
                next = spread - 1;
                return Turn.Previous;
            }
        }

        // The line's own icons as ink coverage (0..1), drawn in code: n x n values, row by row from
        // the bottom (as Texture2D.SetPixels takes them). Each pixel is sampled 4 x 4 times.
        internal static class Icons
        {
            internal const int Size = 64;

            delegate bool Shape(float x, float y);

            static float[] Raster(int n, Shape ink)
            {
                var a = new float[n * n];
                const int s = 4;
                for (int y = 0; y < n; y++)
                {
                    for (int x = 0; x < n; x++)
                    {
                        int hits = 0;
                        for (int j = 0; j < s; j++)
                        {
                            for (int i = 0; i < s; i++)
                            {
                                if (ink(x + (i + 0.5f) / s, y + (j + 0.5f) / s)) { hits++; }
                            }
                        }
                        a[y * n + x] = hits / (float)(s * s);
                    }
                }
                return a;
            }

            static float Len(float x, float y) { return (float)Math.Sqrt(x * x + y * y); }

            // Distance of p to the segment a-b.
            static float Segment(float px, float py, float ax, float ay, float bx, float by)
            {
                float dx = bx - ax, dy = by - ay;
                float t = ((px - ax) * dx + (py - ay) * dy) / (dx * dx + dy * dy);
                t = t < 0f ? 0f : t > 1f ? 1f : t;
                return Len(px - ax - t * dx, py - ay - t * dy);
            }

            // Inside a rectangle of centre c, half sizes h, rounded by r.
            static bool RoundRect(float px, float py, float cx, float cy, float hx, float hy, float r)
            {
                float qx = Math.Abs(px - cx) - (hx - r), qy = Math.Abs(py - cy) - (hy - r);
                float outside = Len(Math.Max(qx, 0f), Math.Max(qy, 0f)) + Math.Min(Math.Max(qx, qy), 0f);
                return outside <= r;
            }

            // A stopwatch: a ring with the crown on top, a side button, and two hands.
            internal static float[] Stopwatch()
            {
                const float cx = 32f, cy = 28f, r = 21f, w = 5f;
                return Raster(Size, (x, y) =>
                {
                    float d = Len(x - cx, y - cy);
                    if (Math.Abs(d - r) <= w / 2f) { return true; }
                    if (RoundRect(x, y, cx, 58f, 7f, 3f, 1.5f)) { return true; }
                    if (Math.Abs(x - cx) <= 2.5f && y >= cy + r && y <= 56f) { return true; }
                    if (Segment(x, y, cx + 15.5f, cy + 15.5f, cx + 20f, cy + 20f) <= 2.5f) { return true; }
                    if (Segment(x, y, cx, cy, cx, cy + 15f) <= 2f) { return true; }
                    if (Segment(x, y, cx, cy, cx + 10f, cy - 5f) <= 2f) { return true; }
                    return d <= 3f;
                });
            }

            // 3 x 5 digits, rows from the top.
            static readonly string[] Digits =
            {
                "111101101101111", "010110010010111", "111001111100111", "111001111001111", "101101111001001",
                "111100111001111", "111100111101111", "111001001001001", "111101111101111", "111101111001111",
            };

            // A car seen from the side, nose to the right: body, cabin with two windows, and two
            // wheels set off from the body by a thin gap.
            static bool Car(float px, float py, float cx, float cy)
            {
                float back = Len(px - (cx - 9f), py - (cy - 4.5f)), front = Len(px - (cx + 9f), py - (cy - 4.5f));
                if (back <= 4f || front <= 4f) { return true; }
                if (back <= 5.5f || front <= 5.5f) { return false; }
                if (RoundRect(px, py, cx, cy, 15f, 4.5f, 2.5f)) { return true; }
                if (RoundRect(px, py, cx - 5.5f, cy + 7f, 2.5f, 2.5f, 0.5f) || RoundRect(px, py, cx + 1.5f, cy + 7f, 2.5f, 2.5f, 0.5f)) { return false; }
                return RoundRect(px, py, cx - 2f, cy + 6.5f, 8f, 4.5f, 3f);
            }

            // Two cars side by side as seen from the side, straight and level, the front one covering
            // the rear one's front with a paper-coloured margin; below the front car's nose the
            // density as a digit in a ring, which a paper-coloured margin sets off from the cars.
            internal static float[] Traffic(int digit)
            {
                string glyph = Digits[digit < 0 || digit > 9 ? 2 : digit];
                const float rearX = 17f, frontX = 34f, carY = 40f;
                const float ringX = 52f, ringY = 25f, ring = 10.5f, stroke = 2f, margin = 2.5f, cell = 2.4f;
                return Raster(Size, (x, y) =>
                {
                    float d = Len(x - ringX, y - ringY);
                    if (d <= ring)
                    {
                        if (d >= ring - stroke) { return true; }
                        int col = (int)Math.Floor((x - (ringX - 1.5f * cell)) / cell);
                        int row = (int)Math.Floor((ringY + 2.5f * cell - y) / cell);
                        return col >= 0 && col < 3 && row >= 0 && row < 5 && glyph[row * 3 + col] == '1';
                    }
                    if (d <= ring + margin) { return false; }
                    if (Car(x, y, frontX, carY)) { return true; }
                    bool nearFront = false;
                    for (int k = 0; k < 8 && !nearFront; k++)
                    {
                        double a = k * Math.PI / 4.0;
                        nearFront = Car(x + margin * (float)Math.Cos(a), y + margin * (float)Math.Sin(a), frontX, carY);
                    }
                    return !nearFront && Car(x, y, rearX, carY);
                });
            }
        }
    }
}
