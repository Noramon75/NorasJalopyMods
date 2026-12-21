using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEngine;
using static NorasJalopyMods.ModLog;
using Group = NorasJalopyMods.BigTimeTrialRules.Group;
using Line = NorasJalopyMods.BigTimeTrialRules.Line;
using TownEdge = NorasJalopyMods.BigTimeTrialRules.TownEdge;
using TrialEvent = NorasJalopyMods.BigTimeTrialRules.TrialEvent;
using WearSample = NorasJalopyMods.BigTimeTrialRules.WearSample;

namespace NorasJalopyMods
{
    // Time trial (QoL > Route): after the story every leg is timed; the best time per group of
    // comparable legs is kept in timetrial.txt in the settings folder. docs/game/route.md.
    //
    // A leg is armed when a route is chosen (RouteGenerator.routeGenerated, the MapRelay with
    // selectedRoute): its group is from = routeLevel, to = routeLevel -/+ 1, the relay's segments,
    // the weather and road icons the travel book shows for it (indices into
    // RouteGenerator.weatherIcons / roadConditionIcons), and the saved traffic density (ES2
    // "aiCount", -1 when never saved). The clock starts when the car leaves the town of the night
    // (spawnedHub, else startingEnvironment) and stops when it reaches the destination (the
    // Hub_CitySpawn with the destination's countryHUBCode, or the HomeLogic of Berlin): in towns 1
    // to 6 at a line across the road, crossed in the leg's direction of travel (BigTimeTrialRules
    // StartEdge, EndEdge, Crossing; the line's ends from the hub's transform), in Berlin at the edge
    // of home's ground area (QolInfoText.TownArea without the road's end). The leg's start and
    // finish lines get walls (TimeTrialGates) once a route is chosen. Of the game only the travel book's route texts 2 and 3 and the red markers move, while the record
    // lines are shown (TimeTrialBook); the book component also puts the markers on the titles for
    // Route marks on the titles (GfxCentredRouteMarks), whatever this mod's switch.
    //
    // The clock is a Stopwatch (real time), stopped while the game is paused. A new scene (load)
    // makes a new component, so a run in progress is gone; a route deleted at night or changed, the
    // switch turned off, a blocking mod turned on, or a failed plausibility check end it
    // without a time. One run per leg.
    public class BigTimeTrial : MonoBehaviour
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.TimeTrial);
        static ModSwitch[] blockers;
        static ModInfo[] blockerInfos;
        static ModSwitch[] required;
        static BigTimeTrial instance;

        // Seconds the final time, a refusal, or an abort stays on screen.
        const float BannerSeconds = 6f;
        // Seconds after arming before the destination is searched (the leg spawns in the frames
        // after the route is locked), and between further searches while it is missing.
        const float DestinationDelay = 2f;
        const float DestinationRetry = 3f;
        const float LineHeight = 22f;

        enum Phase { Idle, Armed, Running }

        RouteGenerator generator;
        UncleLogic uncle;
        CarLogic car;
        RigidbodyController player;

        Phase phase;
        Group group;
        MapRelay relay;
        int armedLevel;
        bool armedHome;
        // The leg had its run (finished, refused, or aborted): no second one until the next leg.
        bool legDone;
        GameObject nightRoot;
        QolInfoTextRules.Area nightArea;
        bool seenInNight;
        // The lines a run starts and ends at; null where the town uses its area (Berlin).
        Line startLine;
        Line endLine;
        // The car's position in the previous frame, for the line crossings.
        Vector3 lastAt;
        bool hasLastAt;
        GameObject destinationRoot;
        QolInfoTextRules.Area destinationArea;
        float nextDestinationSearch;
        readonly Stopwatch clock = new Stopwatch();

        // Plausibility check of the current driving phase.
        bool wasDriving;
        bool checkPending;
        float nextSample;
        WearSample previous;
        readonly List<WearSample> window = new List<WearSample>();

        string banner;
        string bannerSecond;
        float bannerUntil;
        string lastResult = "none";
        TimeTrialBook book;
        TimeTrialPages pages;
        readonly TimeTrialGates gates = new TimeTrialGates();
        GUIStyle white;
        GUIStyle shadow;

        public static void Attach(RouteGenerator rg)
        {
            if (rg == null || rg.GetComponent(typeof(BigTimeTrial)) != null) { return; }
            BigTimeTrial c = rg.gameObject.AddComponent(typeof(BigTimeTrial)) as BigTimeTrial;
            if ((object)c == null) { throw new InvalidOperationException("the time trial component could not be added"); }
            c.generator = rg;
            instance = c;
        }

        // Prefix of mapPageTurner.Trigger: a click on a page corner of the travel book; true when
        // the records pages turned the page instead of the game.
        public static bool PageTurn(mapPageTurner turner)
        {
            try { return instance != null && instance.pages != null && instance.pages.Turn(turner); }
            catch (Exception e)
            {
                Log(Level.Error, "Time trial pages: " + e.Message);
                if (instance != null && instance.pages != null) { instance.pages.Fail(); }
                return false;
            }
        }

        internal static string DescribePages()
        {
            return instance == null || instance.pages == null ? "time trial pages: not started" : instance.pages.Describe();
        }

        void OnDestroy()
        {
            if (phase == Phase.Running) { Log(Level.Info, "Time trial: the scene ended, the run is discarded"); }
            if (instance == this) { instance = null; }
        }

        void Update()
        {
            try { Tick(); }
            catch (Exception e)
            {
                Log(Level.Error, "Time trial: " + e.Message);
                End("error: " + e.Message, null);
            }
            if (book == null) { book = new TimeTrialBook(generator); }
            try { book.Tick(on.On && (StoryDone() || TimeTrialBook.Forced)); }
            catch (Exception e)
            {
                Log(Level.Error, "Time trial book: " + e.Message);
                book.Fail();
            }
            if (pages == null) { pages = new TimeTrialPages(generator); }
            try { pages.Tick(on.On); }
            catch (Exception e)
            {
                Log(Level.Error, "Time trial pages: " + e.Message);
                pages.Fail();
            }
            try { TickGates(); }
            catch (Exception e)
            {
                Log(Level.Error, "Time trial walls: " + e.Message);
                gates.Fail();
            }
        }

        // The walls of the leg's start and finish (TimeTrialGates): once a route with a trial is
        // chosen, the start wall until the run starts and the finish wall until it ends; none while
        // a blocking mod is on (the run would be refused).
        void TickGates()
        {
            bool live = on.On && group != null && phase != Phase.Idle && Blocking() == null;
            bool before = live && phase == Phase.Armed && !legDone;
            bool running = live && phase == Phase.Running;
            gates.Tick(group, before, before || running);
        }

        void Tick()
        {
            if (!on.On) { Reset("Time trial switched off"); return; }
            if (!StoryDone()) { Reset("the story is not finished"); return; }
            if (generator == null || !generator.routeGenerated) { Reset("no route chosen"); return; }
            if (phase == Phase.Idle) { Arm(); }
            else if (generator.routeLevel != armedLevel || generator.drivingTowardsHome != armedHome || relay == null || !relay.selectedRoute)
            {
                End("the route changed", null);
                Reset(null);
                return;
            }
            if (phase == Phase.Idle || group == null) { return; }

            bool paused = QolExtraButtons.GamePaused();
            if (phase == Phase.Running)
            {
                if (paused && clock.IsRunning) { clock.Stop(); }
                else if (!paused && !clock.IsRunning) { clock.Start(); }
                string blocking = Blocking();
                if (blocking != null) { End(blocking, "Time trial ended: " + blocking); return; }
            }

            FindDestination();
            Vector3 at = CarPosition();
            int direction = BigTimeTrialRules.TravelDirection(group);
            if (startLine != null)
            {
                if (hasLastAt && BigTimeTrialRules.Crossing(startLine, lastAt.x, lastAt.z, at.x, at.z) == direction) { Event(TrialEvent.LeftTown); }
            }
            else if (nightArea != null)
            {
                bool inside = nightArea.Contains(at.x, at.z);
                if (inside) { seenInNight = true; }
                else if (seenInNight) { Event(TrialEvent.LeftTown); }
            }
            if (endLine != null)
            {
                if (hasLastAt && BigTimeTrialRules.Crossing(endLine, lastAt.x, lastAt.z, at.x, at.z) == direction) { Event(TrialEvent.EnteredTown); }
            }
            else if (destinationArea != null && destinationArea.Contains(at.x, at.z)) { Event(TrialEvent.EnteredTown); }
            lastAt = at;
            hasLastAt = true;

            if (phase == Phase.Running) { Check(paused); }
        }

        bool StoryDone()
        {
            if (uncle == null) { uncle = Scene.Uncle(); }
            return uncle != null && uncle.uncleGoneForever;
        }

        // Back to no leg (no route, story, or switch); a run in progress ends without a time.
        void Reset(string reason)
        {
            if (phase == Phase.Idle) { return; }
            if (phase == Phase.Running && reason != null) { End(reason, null); }
            phase = Phase.Idle;
            group = null;
            relay = null;
            legDone = false;
            nightRoot = null;
            nightArea = null;
            destinationRoot = null;
            destinationArea = null;
            startLine = null;
            endLine = null;
        }

        // The chosen route's group and the town of the night, once per leg.
        void Arm()
        {
            relay = Chosen();
            if (relay == null) { return; }
            phase = Phase.Armed;
            armedLevel = generator.routeLevel;
            armedHome = generator.drivingTowardsHome;
            legDone = false;
            seenInNight = false;
            hasLastAt = false;
            nextDestinationSearch = Time.realtimeSinceStartup + DestinationDelay;
            Group g = GroupOf(generator, relay, SavedTraffic());
            group = g.Valid ? g : null;
            if (group == null) { Log(Level.Debug, "Time trial: no trial for this leg (" + g.Key + ", conditions " + g.Conditions + ")"); return; }
            GameObject night = generator.spawnedHub != null ? generator.spawnedHub : generator.startingEnvironment;
            int code;
            nightArea = QolInfoText.TownArea(night, out code, true);
            nightRoot = night == null ? null : night.transform.root.gameObject;
            if (nightArea == null || code != group.From)
            {
                nightRoot = FindTown(group.From, null);
                nightArea = QolInfoText.TownArea(nightRoot, out code, true);
            }
            TownEdge edge = BigTimeTrialRules.StartEdge(group);
            startLine = edge == TownEdge.Area ? null : LineOf(nightRoot, group.From, edge);
            Log(Level.Info, "Time trial: leg armed, group " + group.Key + ", conditions " + group.Conditions + ", starts at " + Where(group.From, edge, startLine) + ", ends at " + Where(group.To, BigTimeTrialRules.EndEdge(group), null) + ", town of the night " + (nightArea == null ? "not found" : nightArea.ToString()));
        }

        MapRelay Chosen()
        {
            foreach (GameObject text in new[] { generator.mapText1, generator.mapText2, generator.mapText3 })
            {
                var r = text == null ? null : text.GetComponent(typeof(MapRelay)) as MapRelay;
                if (r != null && r.selectedRoute) { return r; }
            }
            return null;
        }

        // The group a route of the book stands for; the travel book's record line uses the same.
        internal static Group GroupOf(RouteGenerator rg, MapRelay r, int traffic)
        {
            return new Group
            {
                From = rg.routeLevel,
                To = rg.drivingTowardsHome ? rg.routeLevel - 1 : rg.routeLevel + 1,
                Segments = r.distance,
                Weather = IconIndex(r.weatherIcon, rg.weatherIcons),
                Road = IconIndex(r.roadConditionIcon, rg.roadConditionIcons),
                Traffic = traffic,
            };
        }

        // The traffic density the options saved (ES2 "aiCount"), -1 when never saved.
        internal static int SavedTraffic()
        {
            return ES2.Exists("aiCount") ? ES2.Load<int>("aiCount") : -1;
        }

        internal static int IconIndex(GameObject icon, Sprite[] sprites)
        {
            var sr = icon == null ? null : icon.GetComponent(typeof(SpriteRenderer)) as SpriteRenderer;
            if (sr == null || sprites == null) { return -1; }
            for (int i = 0; i < sprites.Length; i++) { if (sprites[i] == sr.sprite) { return i; } }
            return -1;
        }

        // The destination's area and, in towns 1 to 5, its finish line.
        void FindDestination()
        {
            if (destinationArea != null) { return; }
            float now = Time.realtimeSinceStartup;
            if (now < nextDestinationSearch) { return; }
            nextDestinationSearch = now + DestinationRetry;
            destinationRoot = FindTown(group.To, nightRoot);
            int code;
            destinationArea = QolInfoText.TownArea(destinationRoot, out code, true);
            if (destinationArea == null) { return; }
            TownEdge edge = BigTimeTrialRules.EndEdge(group);
            endLine = edge == TownEdge.Area ? null : LineOf(destinationRoot, group.To, edge);
            Log(Level.Debug, "Time trial: destination " + InfoStrings.Town(group.To) + " at " + destinationArea + ", finish " + Where(group.To, edge, endLine));
        }

        // A town's line in the world: the LineSpec's ends in the frame of the town's hub
        // (Hub_CitySpawn on the prefab's root), or null without the hub.
        internal static Line LineOf(GameObject root, int town, TownEdge edge)
        {
            Hub_CitySpawn hub = root == null ? null : root.GetComponentInChildren(typeof(Hub_CitySpawn)) as Hub_CitySpawn;
            return hub == null ? null : LineOf(hub.transform, BigTimeTrialRules.Spec(town, edge));
        }

        internal static Line LineOf(Transform hub, BigTimeTrialRules.LineSpec spec)
        {
            float x, z;
            BigTimeTrialRules.HubLocal(spec.RMin, spec.F, out x, out z);
            Vector3 a = hub.TransformPoint(new Vector3(x, 0f, z));
            BigTimeTrialRules.HubLocal(spec.RMax, spec.F, out x, out z);
            Vector3 b = hub.TransformPoint(new Vector3(x, 0f, z));
            return new Line(a.x, a.z, b.x, b.z);
        }

        static string Where(int town, TownEdge edge, Line line)
        {
            string name = InfoStrings.Town(town);
            if (edge == TownEdge.Area) { return name + "'s area"; }
            string text = name + "'s " + (edge == TownEdge.Arrival ? "arrival" : "departure") + " line";
            if (line == null) { return text; }
            float x, z;
            line.Middle(out x, out z);
            return text + " at " + x.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + " " + z.ToString("0", System.Globalization.CultureInfo.InvariantCulture);
        }

        // The town with the code (0: home in Berlin) that is not the excluded root. Searching the
        // scene costs a few frames' time, so it runs once per leg and retries only while missing.
        static GameObject FindTown(int code, GameObject exclude)
        {
            Type type = code == 0 ? typeof(HomeLogic) : typeof(Hub_CitySpawn);
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(type))
            {
                var c = o as Component;
                if (c == null) { continue; }
                GameObject root = c.transform.root.gameObject;
                if (exclude != null && root == exclude) { continue; }
                var hub = c as Hub_CitySpawn;
                if (hub != null && hub.countryHUBCode != code) { continue; }
                return root;
            }
            return null;
        }

        Vector3 CarPosition()
        {
            if (car == null) { car = Scene.LogicOf(Scene.CarObject()); }
            return car == null ? Vector3.zero : car.transform.position;
        }

        // The debug console build's option "Allow all mods in Time trial" (mods.ini TimeTrialAllowAll):
        // the mods Time trial locks (ModInfo.Locks) are allowed and neither they nor the wear check
        // end a run, so the clock and the lines can be tested with the cheats on (ModCatalog drops
        // the lock in the app and the menus the same way). The release build never lifts them.
        static bool LocksLifted
        {
            get
            {
#if DEV_CONSOLE
                return Settings.On(ModKeys.TimeTrialAllowAll);
#else
                return false;
#endif
            }
        }

        // What keeps a run from counting, as a phrase ("<mod> is on" for a locked mod, "<mod> is
        // off" for a required one), or null.
        string Blocking()
        {
            if (LocksLifted) { return null; }
            if (blockers == null)
            {
                blockers = new ModSwitch[BigTimeTrialRules.BlockingKeys.Length];
                blockerInfos = new ModInfo[blockers.Length];
                for (int i = 0; i < blockers.Length; i++)
                {
                    blockers[i] = new ModSwitch(BigTimeTrialRules.BlockingKeys[i]);
                    // Kept, since this runs every frame of a leg and the catalog's search allocates.
                    blockerInfos[i] = ModCatalog.Current.Find(BigTimeTrialRules.BlockingKeys[i]);
                }
                required = new ModSwitch[BigTimeTrialRules.RequiredKeys.Length];
                for (int i = 0; i < required.Length; i++) { required[i] = new ModSwitch(BigTimeTrialRules.RequiredKeys[i]); }
            }
            foreach (ModSwitch s in required)
            {
                if (!s.On) { return Name(s.Key) + " is off"; }
            }
            for (int i = 0; i < blockers.Length; i++)
            {
                if (IsSet(blockers[i], blockerInfos[i])) { return Name(blockers[i].Key) + " is on"; }
            }
            return null;
        }

        static string Name(string key)
        {
            ModInfo info = ModCatalog.Current.Find(key);
            return info == null ? key : info.Name;
        }

        // A mod differs from the game: its key is set, or for a mod with options
        // (Time of day fixed) it is at an option but the first.
        static bool IsSet(ModSwitch s, ModInfo info)
        {
            if (info == null || !info.HasOptions) { return s.On; }
            string value = s.Value;
            return value.Length > 0 && value != "0" && value != "off" && !string.Equals(value, info.Options[0].Value, StringComparison.OrdinalIgnoreCase);
        }

        void Event(TrialEvent e)
        {
            // Only Tick calls this, after it armed the leg.
            if (group == null) { return; }
            if (phase == Phase.Armed && !legDone && e == BigTimeTrialRules.StartsAt(group)) { Begin(); }
            else if (phase == Phase.Running && e == BigTimeTrialRules.EndsAt(group)) { Finish(); }
        }

        void Begin()
        {
            legDone = true;
            string blocking = Blocking();
            if (blocking != null)
            {
                Log(Level.Info, "Time trial: no run, " + blocking);
                Show("No time trial: " + blocking, null);
                lastResult = "refused (" + blocking + ")";
                return;
            }
            phase = Phase.Running;
            clock.Reset();
            clock.Start();
            wasDriving = false;
            checkPending = false;
            Log(Level.Info, "Time trial: run started, group " + group.Key + ", conditions " + group.Conditions);
        }

        void Finish()
        {
            clock.Stop();
            long ms = clock.ElapsedMilliseconds;
            phase = Phase.Armed;
            bool best = false;
            string error = null;
            try { best = Offer(group, ms); }
            catch (Exception e) { error = e.Message; }
            string time = BigTimeTrialRules.FormatTime(ms);
            lastResult = time + (best ? ", new record" : "") + (error != null ? ", not saved: " + error : "");
            Log(error == null ? Level.Info : Level.Error, "Time trial: run finished, group " + group.Key + ", conditions " + group.Conditions + ", " + lastResult);
            Show(time, best ? "New record!" : null);
        }

        // Ends a run without a time; text (when given) is shown on screen.
        void End(string reason, string text)
        {
            if (phase != Phase.Running) { return; }
            clock.Stop();
            phase = Phase.Armed;
            lastResult = "discarded (" + reason + ")";
            Log(Level.Info, "Time trial: run discarded, " + reason);
            if (text != null) { Show(text, null); }
        }

        void Show(string first, string second)
        {
            banner = first;
            bannerSecond = second;
            bannerUntil = Time.realtimeSinceStartup + BannerSeconds;
        }

        // At the start of each driving phase of a run, 20 samples 0.5 s apart while the car
        // drives on the road at MinSpeed or more (a slower sample or one on dirt or grass starts the
        // window again: tyres on dirt in the rain do not wear in game 1.0). Nothing may rise between
        // two samples; at the end of the window fuel, parts, and tyres must each have gone down.
        void Check(bool paused)
        {
            bool driving = Player.Controller(ref player) != null && player.driving;
            if (driving && !wasDriving)
            {
                checkPending = true;
                previous = null;
                window.Clear();
                nextSample = Time.time;
            }
            wasDriving = driving;
            if (!driving || !checkPending || paused || Time.time < nextSample) { return; }
            nextSample = Time.time + BigTimeTrialRules.SampleSeconds;
            CarPerformance perf = car == null ? null : car.GetComponent(typeof(CarPerformance)) as CarPerformance;
            if (perf == null) { return; }
            WearSample s = Sample(perf);
            if (BigTimeTrialRules.Rose(previous, s)) { WearFailed("a value rose while driving"); return; }
            previous = s;
            var control = car.transform.root.GetComponent(typeof(CarControleScript)) as CarControleScript;
            bool counts = control != null && control.currentSpeed >= BigTimeTrialRules.MinSpeed && !car.ridingThroughDirt && !car.ridingThroughGrass;
            if (!counts) { window.Clear(); return; }
            window.Add(s);
            if (window.Count < BigTimeTrialRules.WindowSamples) { return; }
            checkPending = false;
            if (BigTimeTrialRules.NoDrop(window[0], window[window.Count - 1])) { WearFailed("nothing wore down in 10 s"); return; }
            Log(Level.Debug, "Time trial: wear check passed (fuel " + Diff(window, w => w.Fuel) + ", parts " + Diff(window, w => w.Parts) + ", tyres " + Diff(window, w => w.Tyres) + ")");
        }

        void WearFailed(string reason)
        {
            if (LocksLifted)
            {
                checkPending = false;
                Log(Level.Debug, "Time trial: wear check failed (" + reason + "), ignored with Allow all mods in Time trial");
                return;
            }
            End(reason, BigTimeTrialRules.WearMessage);
        }

        static string Diff(List<WearSample> w, Func<WearSample, float> value)
        {
            return (value(w[w.Count - 1]) - value(w[0])).ToString("0.#####", System.Globalization.CultureInfo.InvariantCulture);
        }

        static WearSample Sample(CarPerformance perf)
        {
            var values = new List<float>();
            EngineComponent tank = Part(perf.installedFuelTank);
            EngineComponent water = Part(perf.waterTankObj);
            EngineComponent battery = Part(perf.installedBattery);
            values.Add(tank == null ? 0f : Pos(tank.currentFuelAmount));
            values.Add(tank == null ? 0f : tank.fuelMix);
            values.Add(water == null ? 0f : water.currentWaterCharges);
            values.Add(battery == null ? 0f : Pos(battery.charge));
            foreach (GameObject p in new[] { perf.installedEngine, perf.installedCarburettor, perf.installedAirFilter, perf.installedIgnitionCoil, perf.installedFuelTank, perf.installedBattery, perf.waterTankObj })
            {
                EngineComponent c = Part(p);
                values.Add(c == null ? 0f : Pos(c.condition));
            }
            var s = new WearSample { Fuel = tank == null ? -1f : Pos(tank.currentFuelAmount) };
            s.Parts = Sum(perf.installedCarburettor, perf.installedAirFilter, perf.installedEngine);
            s.Tyres = Sum(perf.frontLeftTyre, perf.frontRightTyre, perf.rearLeftTyre, perf.rearRightTyre);
            foreach (GameObject t in new[] { perf.frontLeftTyre, perf.frontRightTyre, perf.rearLeftTyre, perf.rearRightTyre })
            {
                EngineComponent c = Part(t);
                values.Add(c == null ? 0f : Pos(c.condition));
            }
            s.Values = values.ToArray();
            return s;
        }

        static float Sum(params GameObject[] parts)
        {
            float sum = 0f;
            bool any = false;
            foreach (GameObject p in parts)
            {
                EngineComponent c = Part(p);
                if (c == null) { continue; }
                any = true;
                sum += Pos(c.condition);
            }
            return any ? sum : -1f;
        }

        static float Pos(float v) { return v > 0f ? v : 0f; }

        static EngineComponent Part(GameObject part)
        {
            return part == null ? null : part.GetComponent(typeof(EngineComponent)) as EngineComponent;
        }

        // The records file in the settings folder.
        internal static string RecordsPath
        {
            get { return SettingsFolder.File(BigTimeTrialRules.FileName); }
        }

        // Counts writes and deletions of the records file, so the travel book reads it again.
        internal static int RecordsVersion;

        internal static void RecordsChanged() { RecordsVersion++; }

        // The travel book's record lines for the debug console's "route trial book".
        internal static string DescribeBook()
        {
            BigTimeTrial t = instance;
            if (t == null) { return "time trial book: no game scene"; }
            return t.book == null ? "time trial book: not started" : t.book.Describe();
        }

        internal static BigTimeTrialRules.RecordFile ReadRecords()
        {
            string path = RecordsPath;
            return BigTimeTrialRules.RecordFile.Parse(File.Exists(path) ? File.ReadAllText(path, Encoding.UTF8) : null);
        }

        internal static void WriteRecords(BigTimeTrialRules.RecordFile file)
        {
            string path = RecordsPath;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            FileUtil.WriteAtomic(path, new UTF8Encoding(false).GetBytes(file.Text()));
            RecordsChanged();
        }

        // Takes the time into the file when it beats the group's record.
        static bool Offer(Group g, long ms)
        {
            BigTimeTrialRules.RecordFile file = ReadRecords();
            if (!file.Writable) { throw new InvalidOperationException("the records file has a newer format"); }
            if (!file.Offer(g, ms)) { return false; }
            WriteRecords(file);
            return true;
        }

        // A start or finish line of a town in the scene, by its LineSpec; for Berlin the place where
        // the road toward Dresden crosses the edge of home's area (BerlinLine). Y is the height of
        // the road at the line's middle.
        internal sealed class TownLine
        {
            public int Town;
            public TownEdge Edge;
            public Line Line;
            public float Y;
            public Transform Hub;

            public string Name
            {
                get
                {
                    string kind = Edge == TownEdge.Arrival ? "arrival" : Edge == TownEdge.Departure ? "departure" : "area edge";
                    return InfoStrings.Town(Town) + " " + kind;
                }
            }
        }

        // The lines of every town hub the scene holds now (the leg's start town and destination).
        internal static List<TownLine> SceneLines()
        {
            var list = new List<TownLine>();
            TownLine berlin = BerlinLine();
            if (berlin != null) { list.Add(berlin); }
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(Hub_CitySpawn)))
            {
                var hub = o as Hub_CitySpawn;
                if (hub == null) { continue; }
                int town = hub.countryHUBCode;
                if (!BigTimeTrialRules.HasLines(town)) { continue; }
                list.Add(Make(town, TownEdge.Arrival, hub.transform, LineOf(hub.transform, BigTimeTrialRules.Spec(town, TownEdge.Arrival))));
                if (BigTimeTrialRules.HasDeparture(town)) { list.Add(Make(town, TownEdge.Departure, hub.transform, LineOf(hub.transform, BigTimeTrialRules.Spec(town, TownEdge.Departure)))); }
            }
            return list;
        }

        // Berlin has no line of its own: a leg from Berlin starts and one into Berlin ends at the
        // edge of home's area (Tick). Where the road toward Dresden (from the gate toward
        // HomeLogic.continueTarget) leaves that area, this line stands across it, its forward side
        // toward Dresden; it shows the place (markers, route trial lines, the console's teleport)
        // and is not used for the clock. Null without home.
        // The gate stands at one edge of the road (the carriageways lie about 0 to 26 units to its
        // side there), so the line is centred on the road surface found across that place: the
        // run of road-named colliders (RoadSpan) nearest the gate's line, BerlinMargin wider on
        // either side; without road there, BerlinHalfWidth around the gate's line.
        const float BerlinHalfWidth = 20f, BerlinScan = 45f, BerlinMargin = 3f;

        static TownLine BerlinLine()
        {
            HomeLogic logic = Scene.NearestHome();
            if (logic == null || logic.gateObj == null || logic.continueTarget == null) { return null; }
            int code;
            QolInfoTextRules.Area area = QolInfoText.TownArea(logic.transform.root.gameObject, out code, true);
            if (area == null) { return null; }
            Vector3 gate = logic.gateObj.transform.position, road = logic.continueTarget.transform.position - gate;
            road.y = 0f;
            float length = road.magnitude;
            if (length < 1f) { return null; }
            road.Normalize();
            float t = 0f;
            while (t < length && area.Contains(gate.x + road.x * t, gate.z + road.z * t)) { t += 1f; }
            float px = gate.x + road.x * t, pz = gate.z + road.z * t;
            // Line.Forward is (-ez, ex) of A->B, so A->B = (road.z, -road.x) puts forward on the road.
            float ux = road.z, uz = -road.x, from, to;
            if (RoadSpan(px, pz, ux, uz, gate.y, out from, out to)) { from -= BerlinMargin; to += BerlinMargin; }
            else { from = -BerlinHalfWidth; to = BerlinHalfWidth; }
            var line = new Line(px + ux * from, pz + uz * from, px + ux * to, pz + uz * to);
            float mx, mz;
            line.Middle(out mx, out mz);
            return new TownLine { Town = 0, Edge = TownEdge.Area, Line = line, Hub = logic.transform, Y = GroundY(mx, mz, gate.y) };
        }

        // The road surface across x/z along the unit vector ux/uz within BerlinScan: the
        // contiguous run of 1-unit samples whose ground is a road-named collider (GroundY's rule)
        // that lies nearest the middle, as offsets from x/z. False when no sample is road.
        static bool RoadSpan(float x, float z, float ux, float uz, float near, out float from, out float to)
        {
            from = to = 0f;
            bool found = false;
            float best = float.MaxValue, runFrom = 0f;
            bool inRun = false;
            for (float s = -BerlinScan; s <= BerlinScan + 0.5f; s += 1f)
            {
                bool road = s <= BerlinScan && IsRoad(x + ux * s, z + uz * s, near);
                if (road && !inRun) { runFrom = s; inRun = true; }
                if (!road && inRun)
                {
                    inRun = false;
                    float runTo = s - 1f, distance = runFrom > 0f ? runFrom : runTo < 0f ? -runTo : 0f;
                    if (distance < best) { best = distance; from = runFrom; to = runTo; found = true; }
                }
            }
            return found;
        }

        // A road-named surface at the top, or within a unit below it (the terrain's grass plane
        // reaches under and partly over the road's edges at home).
        static bool IsRoad(float x, float z, float near)
        {
            List<RaycastHit> hits = GroundHits(x, z, near);
            foreach (RaycastHit hit in hits)
            {
                if (hit.point.y < hits[0].point.y - 1f) { break; }
                if (hit.collider.name.IndexOf("road", StringComparison.OrdinalIgnoreCase) >= 0) { return true; }
            }
            return false;
        }

        static TownLine Make(int town, TownEdge edge, Transform hub, Line line)
        {
            float x, z;
            line.Middle(out x, out z);
            return new TownLine { Town = town, Edge = edge, Line = line, Hub = hub, Y = GroundY(x, z, hub.position.y) };
        }

        // The road's height at x/z: the highest solid surface whose collider is named as a road
        // (Road_1, CSFR_Road_1-1_01_376, 2-2_Road_01_COPYME_101, ...), else the highest one, else
        // near. A town gate's beam or a hill over a tunnel stands above the road at some lines.
        // Searched from well above the hub (the hubs' roads lie up to about 70 units below or
        // above their origin).
        static float GroundY(float x, float z, float near)
        {
            List<RaycastHit> hits = GroundHits(x, z, near);
            foreach (RaycastHit hit in hits)
            {
                if (hit.collider.name.IndexOf("road", StringComparison.OrdinalIgnoreCase) >= 0) { return hit.point.y; }
            }
            return hits.Count > 0 ? hits[0].point.y : near;
        }

        // The solid surfaces below x/z, highest first: no triggers, no rigidbodies (cars, items),
        // nothing of the mods' own objects.
        internal static List<RaycastHit> GroundHits(float x, float z, float near)
        {
            var hits = new List<RaycastHit>();
            foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(x, near + 200f, z), Vector3.down, 400f))
            {
                if (hit.collider == null || hit.collider.isTrigger || hit.rigidbody != null) { continue; }
                if (hit.collider.transform.root.name.StartsWith("NorasJalopyMods", StringComparison.Ordinal)) { continue; }
                hits.Add(hit);
            }
            hits.Sort((a, b) => b.point.y.CompareTo(a.point.y));
            return hits;
        }

        // Places for the debug console's teleport, Gap units before a line in the direction a leg
        // crosses it: "start <town>" before the town's departure line (outbound), "finish <town>"
        // before its arrival line coming from the previous town; with home the homebound legs:
        // "start <town> home" in the town before its arrival line, "finish <town> home" on the road
        // before its departure line. Berlin: "start berlin" is the car's place at home,
        // "finish berlin home" the road from Dresden outside home's area. Only towns of the
        // current leg exist in the scene.
        const float Gap = 15f;

        internal static bool TestPlace(bool start, int town, bool home, out Vector3 target, out Quaternion heading, out string error)
        {
            target = Vector3.zero;
            heading = Quaternion.identity;
            error = null;
            if (town == 0) { return HomePlace(start, home, out target, out heading, out error); }
            if (start != home && !BigTimeTrialRules.HasDeparture(town)) { error = "Istanbul has no line toward a next town"; return false; }
            TownEdge edge = start != home ? TownEdge.Departure : TownEdge.Arrival;
            TownLine line = null;
            foreach (TownLine l in SceneLines()) { if (l.Town == town && l.Edge == edge) { line = l; } }
            if (line == null) { error = InfoStrings.Town(town) + " is not in the scene (town <n> first)"; return false; }
            float x, z, fx, fz;
            line.Line.Middle(out x, out z);
            line.Line.Forward(out fx, out fz);
            // Outbound the leg crosses toward the line's forward side, so it comes from behind it.
            float side = home ? 1f : -1f;
            float px = x + side * fx * Gap, pz = z + side * fz * Gap;
            target = new Vector3(px, GroundY(px, pz, line.Y) + 1f, pz);
            heading = Quaternion.LookRotation(new Vector3(-side * fx, 0f, -side * fz), Vector3.up);
            return true;
        }

        static bool HomePlace(bool start, bool home, out Vector3 target, out Quaternion heading, out string error)
        {
            target = Vector3.zero;
            heading = Quaternion.identity;
            error = null;
            HomeLogic logic = Scene.NearestHome();
            if (logic == null) { error = "Berlin is not in the scene"; return false; }
            if (start && !home)
            {
                if (logic.carStartLoc == null) { error = "no car place at home"; return false; }
                target = logic.carStartLoc.position + Vector3.up;
                heading = Quaternion.Euler(0f, logic.carStartLoc.eulerAngles.y, 0f);
                return true;
            }
            if (start || !home) { error = "Berlin has only its line toward Dresden: start berlin, finish berlin home"; return false; }
            TownLine line = BerlinLine();
            if (line == null) { error = "home's area, gate, or road not found"; return false; }
            // Gap units past the area's edge on the road toward Dresden, facing home.
            float x, z, fx, fz;
            line.Line.Middle(out x, out z);
            line.Line.Forward(out fx, out fz);
            float px = x + fx * Gap, pz = z + fz * Gap;
            target = new Vector3(px, GroundY(px, pz, line.Y) + 1f, pz);
            heading = Quaternion.LookRotation(new Vector3(-fx, 0f, -fz), Vector3.up);
            return true;
        }

        // The state for the debug console's "route trial".
        internal static string Describe()
        {
            var sb = new StringBuilder("time trial: ");
            sb.Append(on.On ? "on" : "off");
            BigTimeTrial t = instance;
            if (t == null) { return sb.Append(", no game scene").ToString(); }
            sb.Append(", story ").Append(t.StoryDone() ? "finished" : "not finished");
            sb.Append(", ").Append(t.phase.ToString().ToLowerInvariant());
            if (t.group != null)
            {
                sb.Append("\n  group ").Append(t.group.Key).Append(" (").Append(InfoStrings.Town(t.group.From)).Append(" > ").Append(InfoStrings.Town(t.group.To))
                    .Append(", ").Append(t.group.Segments).Append(" segments), run ").Append(InfoStrings.Weather(t.group.Weather)).Append(", ").Append(InfoStrings.Road(t.group.Road))
                    .Append(", traffic ").Append(t.group.Traffic);
                Vector3 at = t.CarPosition();
                sb.Append("\n  starts at ").Append(LineText(t.group.From, BigTimeTrialRules.StartEdge(t.group), t.startLine, at))
                    .Append(", ends at ").Append(LineText(t.group.To, BigTimeTrialRules.EndEdge(t.group), t.endLine, at)).Append(t.legDone ? ", leg done" : "");
                sb.Append("\n  town of the night ").Append(t.nightArea == null ? "not found" : t.nightArea + (t.nightArea.Contains(at.x, at.z) ? ", car inside" : ", car outside")).Append(t.seenInNight ? ", car was inside" : "");
                sb.Append("\n  destination ").Append(t.destinationArea == null ? "not found" : t.destinationArea + (t.destinationArea.Contains(at.x, at.z) ? ", car inside" : ", car outside"));
                BigTimeTrialRules.Record best = null;
                try { best = ReadRecords().Best(t.group); } catch (Exception e) { sb.Append("\n  records: ").Append(e.Message); }
                sb.Append("\n  record ").Append(best == null ? "none" : BigTimeTrialRules.FormatTime(best.Ms) + " (run " + InfoStrings.Weather(best.Group.Weather) + ", " + InfoStrings.Road(best.Group.Road) + ", traffic " + best.Group.Traffic + ")");
            }
            if (t.phase == Phase.Running)
            {
                sb.Append("\n  running ").Append(BigTimeTrialRules.FormatTime(t.clock.ElapsedMilliseconds)).Append(t.clock.IsRunning ? "" : " (paused)");
                sb.Append(", wear check ").Append(t.checkPending ? "running (" + t.window.Count + " of " + BigTimeTrialRules.WindowSamples + " samples)" : "idle");
            }
            string blocking = t.Blocking();
            if (blocking != null) { sb.Append("\n  blocked: ").Append(blocking); }
            sb.Append("\n  last run ").Append(t.lastResult);
            sb.Append("\n  file ").Append(RecordsPath);
            return sb.ToString();
        }

        // A start or finish for "route trial": the line with the car's signed distance from it
        // (positive on its forward side, the outbound direction), or the town's area.
        static string LineText(int town, TownEdge edge, Line line, Vector3 car)
        {
            string text = Where(town, edge, line);
            if (line == null) { return edge == TownEdge.Area ? text : text + " (not found yet)"; }
            float length = line.Length;
            float d = length > 0f ? line.Side(car.x, car.z) / length : 0f;
            return text + ", car " + d.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " m";
        }

        void OnGUI()
        {
            bool running = phase == Phase.Running && on.On;
            bool showBanner = banner != null && Time.realtimeSinceStartup < bannerUntil;
            if (!running && !showBanner) { return; }
            if (white == null)
            {
                white = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.UpperCenter };
                white.normal.textColor = Color.white;
                shadow = new GUIStyle(white);
                shadow.normal.textColor = Color.black;
            }
            float y = 10f;
            if (running) { Draw(y, BigTimeTrialRules.FormatTime(clock.ElapsedMilliseconds)); y += LineHeight; }
            if (showBanner)
            {
                Draw(y, banner);
                if (bannerSecond != null) { Draw(y + LineHeight, bannerSecond); }
            }
        }

        void Draw(float y, string text)
        {
            var r = new Rect(12f, y, Screen.width - 24f, LineHeight);
            GUI.Label(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), text, shadow);
            GUI.Label(r, text, white);
        }
    }
    // The record line under each route of the travel book (BigTimeTrialRules.Book for the layout):
    // stopwatch, ": time (", the route's weather and road icons, the traffic icon, ")". Built once
    // per route as a child of its route text, so it moves, shows, and hides with it: the texts are
    // clones of the route's distance text (font, material, layer), the icons clones of its weather
    // icon (a SpriteRenderer tinted black; layer and material kept), the weather and road ones with
    // the sprites the route shows, the stopwatch and traffic ones with sprites drawn in code
    // (BigTimeTrialRules.Icons). Its time is the record of the route's group (BigTimeTrial.GroupOf,
    // as a run arms it), read again when the book opens, a route's length, weather, or road changes
    // (route roll, Routes can be rerolled, direction switch), the leg changes, or the records file is written.
    // While the line is on, route 1 stands Book.Shift higher and route 3 as much lower; the game
    // never moves the route texts itself, so their scene positions are restored when it goes off.
    sealed class TimeTrialBook
    {
        internal const string LineName = "NJM_TimeTrialLine";
        // The debug console shows the line before the story's end.
        internal static bool Forced { get; set; }

        sealed class Line
        {
            public Transform Text;
            public MapRelay Relay;
            public Vector3 Home;
            // The route's red cross and red circle (MapRelay.redCross, redCirc), children of the
            // route text; moved onto the route's title while the lines are shown or Route marks on
            // the titles is on (HelperRouteMarks).
            public Transform Cross, Circle;
            public Vector3 CrossHome, CircleHome;
            public GameObject Root;
            public TextMesh Time, Open, Close;
            public SpriteRenderer Watch, Weather, Road, Traffic;
            public int Digit = -1;
            public int Signature = int.MinValue;
            public string Key = "";
            public string Shown = "";
            // Whether the group has a record: without one the line is only the stopwatch and the
            // empty time, no parentheses and no icons.
            public bool HasRecord;
        }

        readonly RouteGenerator generator;
        readonly Line[] lines = new Line[3];
        MapLogic map;
        bool failed;
        bool wasOpen;
        bool shifted;
        int traffic = -1;
        int version = -1;
        BigTimeTrialRules.RecordFile records;
        static Sprite watchSprite;
        static readonly Sprite[] trafficSprites = new Sprite[10];

        internal TimeTrialBook(RouteGenerator rg) { generator = rg; }

        internal void Fail()
        {
            failed = true;
            try { Apply(false); } catch (Exception) { }
        }

        internal void Tick(bool active)
        {
            if (failed || generator == null) { return; }
            if (!Found()) { return; }
            Apply(active);
            if (!active) { wasOpen = false; return; }
            if (map == null) { map = generator.mapObject == null ? null : generator.mapObject.GetComponent(typeof(MapLogic)) as MapLogic; }
            bool open = map != null && map.isBookOpen && lines[0].Text.gameObject.activeInHierarchy;
            if (!open) { wasOpen = false; return; }
            bool reread = !wasOpen || version != BigTimeTrial.RecordsVersion;
            if (!wasOpen) { traffic = BigTimeTrial.SavedTraffic(); }
            wasOpen = true;
            if (reread)
            {
                version = BigTimeTrial.RecordsVersion;
                records = BigTimeTrial.ReadRecords();
            }
            for (int i = 0; i < 3; i++) { Refresh(lines[i], reread); }
        }

        bool Found()
        {
            if (lines[0] != null) { return true; }
            GameObject[] texts = { generator.mapText1, generator.mapText2, generator.mapText3 };
            for (int i = 0; i < 3; i++)
            {
                MapRelay r = texts[i] == null ? null : texts[i].GetComponent(typeof(MapRelay)) as MapRelay;
                if (r == null || r.distanceObj == null || r.weatherIcon == null || r.roadConditionIcon == null)
                {
                    Log(Level.Warn, "Time trial: the route texts of the travel book are missing");
                    failed = true;
                    return false;
                }
            }
            for (int i = 0; i < 3; i++)
            {
                MapRelay r = texts[i].GetComponent(typeof(MapRelay)) as MapRelay;
                var l = new Line { Text = texts[i].transform, Relay = r, Home = texts[i].transform.localPosition };
                l.Cross = Marker(r.redCross, out l.CrossHome);
                l.Circle = Marker(r.redCirc, out l.CircleHome);
                lines[i] = l;
            }
            return true;
        }

        static Transform Marker(GameObject marker, out Vector3 home)
        {
            home = marker == null ? Vector3.zero : marker.transform.localPosition;
            return marker == null ? null : marker.transform;
        }

        // Shows or hides the lines, moves routes 2 and 3, and puts the markers onto the titles
        // while the lines are shown or Route marks on the titles is on; the values follow
        // BigTimeTrialRules.Book and HelperRouteMarks live.
        void Apply(bool active)
        {
            bool centre = active || GfxCentredRouteMarks.On;
            for (int i = 0; i < 3; i++)
            {
                Line l = lines[i];
                float units = active ? BigTimeTrialRules.Book.RouteOffset(i + 1) : 0f;
                Vector3 want = l.Home + l.Text.localRotation * Vector3.up * (units * l.Text.localScale.y);
                if (l.Text.localPosition != want) { l.Text.localPosition = want; }
                HelperRouteMarks.Place(l.Cross, l.CrossHome, centre, HelperRouteMarks.CrossX[i], HelperRouteMarks.CrossY[i]);
                HelperRouteMarks.Place(l.Circle, l.CircleHome, centre, HelperRouteMarks.CircleX[i], HelperRouteMarks.CircleY[i]);
                if (active && l.Root == null) { Build(l); }
                if (l.Root != null && l.Root.activeSelf != active) { l.Root.SetActive(active); }
            }
            if (shifted != active)
            {
                shifted = active;
                Log(Level.Debug, "Time trial: travel book record lines " + (active ? "shown" : "hidden"));
            }
        }

        void Build(Line l)
        {
            var root = new GameObject(LineName);
            root.layer = l.Text.gameObject.layer;
            root.transform.parent = l.Text;
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;
            l.Root = root;
            l.Time = TextClone(l, "Time");
            l.Open = TextClone(l, "Open");
            l.Open.text = BigTimeTrialRules.Book.OpenText;
            l.Close = TextClone(l, "Close");
            l.Close.text = BigTimeTrialRules.Book.CloseText;
            l.Watch = IconClone(l, "Stopwatch", true);
            l.Weather = IconClone(l, "Weather", false);
            l.Road = IconClone(l, "Road", false);
            l.Traffic = IconClone(l, "Traffic", true);
            l.Watch.sprite = WatchSprite();
            root.SetActive(false);
        }

        TextMesh TextClone(Line l, string name)
        {
            var go = UnityEngine.Object.Instantiate(l.Relay.distanceObj) as GameObject;
            go.name = name;
            go.transform.parent = l.Root.transform;
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            go.SetActive(true);
            var text = go.GetComponent(typeof(TextMesh)) as TextMesh;
            text.anchor = TextAnchor.UpperLeft;
            return text;
        }

        // A clone of the route's weather icon. The game's icons stand turned half round (their back
        // faces the reader, mirrored); the own drawings face the reader as the texts do.
        SpriteRenderer IconClone(Line l, string name, bool own)
        {
            var go = UnityEngine.Object.Instantiate(l.Relay.weatherIcon) as GameObject;
            go.name = name;
            Quaternion turn = l.Relay.weatherIcon.transform.localRotation;
            go.transform.parent = l.Root.transform;
            go.transform.localRotation = own ? Quaternion.identity : turn;
            go.SetActive(true);
            return go.GetComponent(typeof(SpriteRenderer)) as SpriteRenderer;
        }

        internal static Sprite Drawn(float[] ink, string name)
        {
            int n = BigTimeTrialRules.Icons.Size;
            var tex = new Texture2D(n, n, TextureFormat.ARGB32, false);
            tex.name = name;
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[n * n];
            for (int i = 0; i < pixels.Length; i++) { pixels[i] = new Color(1f, 1f, 1f, ink[i]); }
            tex.SetPixels(pixels);
            tex.Apply();
            // 100 px per unit, as the game's 64 px book icons.
            Sprite s = Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), 100f);
            s.name = name;
            return s;
        }

        internal static Sprite WatchSprite()
        {
            if (watchSprite == null) { watchSprite = Drawn(BigTimeTrialRules.Icons.Stopwatch(), "NJM_Stopwatch"); }
            return watchSprite;
        }

        internal static Sprite TrafficSprite(int digit)
        {
            if (trafficSprites[digit] == null) { trafficSprites[digit] = Drawn(BigTimeTrialRules.Icons.Traffic(digit), "NJM_Traffic" + digit); }
            return trafficSprites[digit];
        }

        // The record of the route's group (from, to, length) with the icons of the run that set it:
        // its weather, road, and traffic density, not the route's.
        void Refresh(Line l, bool reread)
        {
            if (l.Root == null) { return; }
            int signature = (l.Relay.distance * 16 + generator.routeLevel) * 2 + (generator.drivingTowardsHome ? 1 : 0);
            if (reread || signature != l.Signature)
            {
                l.Signature = signature;
                Group g = BigTimeTrial.GroupOf(generator, l.Relay, traffic);
                BigTimeTrialRules.Record best = g.Valid && records != null ? records.Best(g) : null;
                l.Key = g.Key;
                l.Shown = BigTimeTrialRules.Book.TimeText(best);
                l.HasRecord = best != null;
                l.Time.text = l.Shown;
                if (best != null)
                {
                    l.Weather.sprite = Indexed(generator.weatherIcons, best.Group.Weather);
                    l.Road.sprite = Indexed(generator.roadConditionIcons, best.Group.Road);
                    int digit = BigTimeTrialRules.Book.TrafficDigit(best.Group.Traffic);
                    if (digit != l.Digit) { l.Digit = digit; l.Traffic.sprite = TrafficSprite(digit); }
                }
            }
            Place(l);
        }

        internal static Sprite Indexed(Sprite[] sprites, int index)
        {
            return sprites != null && index >= 0 && index < sprites.Length ? sprites[index] : null;
        }

        // Every frame while shown, so the console's tunables and the texts' sizes (measured from
        // what is drawn, a frame after a text change) apply at once.
        void Place(Line l)
        {
            float size = BigTimeTrialRules.Book.TextSize;
            l.Time.characterSize = size;
            l.Open.characterSize = size;
            l.Close.characterSize = size;
            float tMin, tMid, oMin, oMax, oMid, cMin, cMid, unused;
            Extent(l.Time, size, out tMin, out unused, out tMid);
            Extent(l.Open, size, out oMin, out oMax, out oMid);
            Extent(l.Close, size, out cMin, out unused, out cMid);
            // roadConditionIcons[0] (good road) is blank in the game's book: no room is kept for it.
            bool road = l.HasRecord && l.Road.sprite != null && l.Road.sprite != generator.roadConditionIcons[0];
            if (l.Road.enabled != road) { l.Road.enabled = road; }
            if (l.Weather.enabled != l.HasRecord) { l.Weather.enabled = l.HasRecord; }
            if (l.Traffic.enabled != l.HasRecord) { l.Traffic.enabled = l.HasRecord; }
            Shown(l.Open, l.HasRecord);
            Shown(l.Close, l.HasRecord);
            BigTimeTrialRules.Book.Layout p = BigTimeTrialRules.Book.Place(tMin, tMid, oMin, oMax, oMid, cMin, cMid, road);
            float z = l.Relay.distanceObj.transform.localPosition.z;
            float iconZ = l.Relay.weatherIcon.transform.localPosition.z;
            Set(l.Time.transform, new Vector3(p.TimeX, p.TimeY, z));
            Set(l.Open.transform, new Vector3(p.OpenX, p.OpenY, z));
            Set(l.Close.transform, new Vector3(p.CloseX, p.CloseY, z));
            Icon(l.Watch, p.Watch, p.Y, iconZ);
            Icon(l.Weather, p.Weather, p.Y, iconZ);
            Icon(l.Road, p.Road, p.Y, iconZ);
            Icon(l.Traffic, p.Traffic, p.Y, iconZ, BigTimeTrialRules.Book.TrafficScale);
        }

        internal static void Set(Transform t, Vector3 at)
        {
            if (t.localPosition != at) { t.localPosition = at; }
        }

        // A 64 px sprite at 100 px per unit is 0.64 units across; the clone keeps its sign of scale.
        internal static void Icon(SpriteRenderer icon, float x, float y, float z, float factor = 1f)
        {
            Set(icon.transform, new Vector3(x, y, z));
            float scale = BigTimeTrialRules.Book.IconSize * factor / 0.64f;
            Vector3 s = icon.transform.localScale;
            var want = new Vector3(Mathf.Sign(s.x) * scale, Mathf.Sign(s.y) * scale, Mathf.Sign(s.z) * scale);
            if (s != want) { icon.transform.localScale = want; }
        }

        // The parentheses show only with a record (Extent measures a text only while it is shown).
        internal static void Shown(TextMesh text, bool on)
        {
            Renderer r = text.renderer;
            if (r != null && r.enabled != on) { r.enabled = on; }
        }

        // The text's extent against its pivot, in its own units (min x, max x, centre y), from the
        // renderer's bounds: the TextMesh in the book keeps its mesh to itself (its MeshFilter has
        // none). The bounds are the world box around the flat text, so the half sizes along the
        // text's x and y axes follow from them by least squares. An estimate while nothing is drawn.
        internal static void Extent(TextMesh text, float size, out float min, out float max, out float mid)
        {
            Renderer r = text.renderer;
            if (r != null && r.enabled && !string.IsNullOrEmpty(text.text))
            {
                Bounds b = r.bounds;
                Matrix4x4 m = text.transform.localToWorldMatrix;
                Vector3 ax = Abs(m.MultiplyVector(Vector3.right)), ay = Abs(m.MultiplyVector(Vector3.up));
                float a11 = Vector3.Dot(ax, ax), a12 = Vector3.Dot(ax, ay), a22 = Vector3.Dot(ay, ay);
                float det = a11 * a22 - a12 * a12;
                // Relative test: the book's texts stand at scale 0.0005, so the terms are tiny.
                if (b.size.sqrMagnitude > 0f && det > 1e-6f * a11 * a22)
                {
                    float b1 = Vector3.Dot(ax, b.extents), b2 = Vector3.Dot(ay, b.extents);
                    float hx = (a22 * b1 - a12 * b2) / det;
                    Vector3 c = text.transform.InverseTransformPoint(b.center);
                    min = c.x - hx;
                    max = c.x + hx;
                    mid = c.y;
                    return;
                }
            }
            min = 0f;
            max = BigTimeTrialRules.Book.EstimateWidth(text.text, size);
            mid = -size;
        }

        static Vector3 Abs(Vector3 v) { return new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z)); }

        internal string Describe()
        {
            var sb = new StringBuilder("time trial book: ");
            sb.Append(failed ? "failed" : shifted ? "lines on" : "lines off").Append(Forced ? " (forced)" : "");
            sb.Append(", book ").Append(wasOpen ? "open on the routes" : "closed or elsewhere");
            sb.Append(", traffic ").Append(traffic);
            sb.Append("\n  marks at the title's centre plus");
            for (int r = 0; r < 3; r++)
            {
                sb.Append(r == 0 ? " " : "; ").Append("route ").Append(r + 1)
                    .Append(" circle ").Append(HelperRouteMarks.CircleX[r]).Append(" ").Append(HelperRouteMarks.CircleY[r])
                    .Append(", cross ").Append(HelperRouteMarks.CrossX[r]).Append(" ").Append(HelperRouteMarks.CrossY[r]);
            }
            sb.Append("\n  shift ").Append(BigTimeTrialRules.Book.Shift).Append(", line y ").Append(BigTimeTrialRules.Book.LineY)
                .Append(", icon ").Append(BigTimeTrialRules.Book.IconSize).Append(", x ").Append(BigTimeTrialRules.Book.StartX)
                .Append(", gap ").Append(BigTimeTrialRules.Book.Gap).Append(", text ").Append(BigTimeTrialRules.Book.TextSize)
                .Append(", time column ").Append(BigTimeTrialRules.Book.TimeColumn);
            for (int i = 0; i < 3; i++)
            {
                Line l = lines[i];
                if (l == null) { continue; }
                sb.Append("\n  route ").Append(i + 1).Append(": key ").Append(l.Key).Append(", \"").Append(l.Shown).Append("\"");
                sb.Append(", text at ").Append(l.Text.localPosition.ToString("F4")).Append(" (scene ").Append(l.Home.ToString("F4")).Append(")");
                if (l.Time != null)
                {
                    float mn, mx, md;
                    Extent(l.Time, BigTimeTrialRules.Book.TextSize, out mn, out mx, out md);
                    MeshFilter f = l.Time.GetComponent(typeof(MeshFilter)) as MeshFilter;
                    int vertices = f == null || f.sharedMesh == null ? -1 : f.sharedMesh.vertexCount;
                    sb.Append(", time at ").Append(l.Time.transform.localPosition.ToString("F1")).Append(" width ").Append((mx - mn).ToString("F1"))
                        .Append(" (mesh filter vertices ").Append(vertices).Append(")");
                }
                if (l.Traffic != null) { sb.Append(", traffic icon at ").Append(l.Traffic.transform.localPosition.ToString("F1")); }
                if (l.Cross != null) { sb.Append(", cross ").Append(l.Cross.parent == l.Text ? "" : "under " + l.Cross.parent.name + " ").Append("at ").Append(l.Cross.localPosition.ToString("F1")); }
                if (l.Circle != null) { sb.Append(", circle ").Append(l.Circle.parent == l.Text ? "" : "under " + l.Circle.parent.name + " ").Append("at ").Append(l.Circle.localPosition.ToString("F1")); }
                if (l.Text.renderer != null) { sb.Append(", title centre ").Append(l.Text.InverseTransformPoint(l.Text.renderer.bounds.center).ToString("F1")); }
            }
            return sb.ToString();
        }
    }

    // The records pages (BigTimeTrialRules.Pages): six spreads between the stats and the stamps,
    // one per leg. The leaf turns with the book's own animations, since the book has no clips for
    // more spreads: forward the stamps turn (Page2Turn) is played again from its start, back the
    // stamps turn back (Page2TurnBack) and then the stamps spread's rest pose (Page2Static). The
    // leaf jumps between poses for one frame there, which cannot be seen: both of its sides are
    // blank. The game's MapLogic.pageNumber stays 2 on the records spreads; the content of the
    // pages is not part of the leaf, so it is hidden and shown at the game's own times of a turn.
    sealed class TimeTrialPages
    {
        internal const string RootName = "NJM_TimeTrialPages";
        // Seconds after the click: the old content goes, the new one comes, the leaf rests (after
        // Page2TurnBack's 0.38 s), the turn is over (the game's own times, mapPageTurner and
        // MapLogic.Page1Go).
        const float HideAt = 0.1f, ShowAt = 0.3f, RestAt = 0.45f, DoneAt = 1f;
        const string KmKey = "ui_kilomet_01";

        sealed class Row
        {
            public GameObject Root;
            public TextMesh Length, Time, Open, Close;
            public SpriteRenderer Watch, Weather, Road, Traffic;
            public bool HasRecord;
            public int Digit = -1;
        }

        sealed class Page
        {
            public bool Right;
            public TextMesh Title;
            public readonly List<Row> Rows = new List<Row>();
            public int Used;
        }

        readonly RouteGenerator generator;
        MapLogic map;
        Animator anim;
        SphereCollider rightCorner;
        MapRelay iconSource;
        GameObject root;
        readonly Page[] pages = new Page[2];
        bool failed;
        bool active;
        // 0 outside the records spreads, 1 to Spreads on them, Spreads + 1 on the stamps reached
        // through them (BigTimeTrialRules.Pages.Decide).
        int spread;
        // The spread whose content is shown, 0 for none.
        int shown;
        int filled;
        int version = -1;
        BigTimeTrialRules.RecordFile records;

        // The running turn.
        BigTimeTrialRules.Pages.Turn turn;
        bool turning;
        float started;
        int target;
        bool hid, showed, rested;

        internal TimeTrialPages(RouteGenerator rg) { generator = rg; }

        internal void Fail()
        {
            failed = true;
            try { shown = 0; if (root != null) { root.SetActive(false); } } catch (Exception) { }
            // A turn cut off would leave the book's page corners without reaction.
            if (turning && map != null) { map.isTurningPage = false; }
            turning = false;
        }

        bool Found()
        {
            if (map != null) { return true; }
            MapLogic m = generator == null || generator.mapObject == null ? null : generator.mapObject.GetComponent(typeof(MapLogic)) as MapLogic;
            MapRelay relay = generator == null || generator.mapText1 == null ? null : generator.mapText1.GetComponent(typeof(MapRelay)) as MapRelay;
            if (m == null || m.animatedBook == null || m.pageTurnerR == null || m.statsHeader == null || m.statsHeader.transform.parent == null || relay == null || relay.weatherIcon == null)
            {
                Log(Level.Warn, "Time trial: the travel book's pages are missing, no records pages");
                failed = true;
                return false;
            }
            anim = m.animatedBook.GetComponent(typeof(Animator)) as Animator;
            rightCorner = m.pageTurnerR.GetComponent(typeof(SphereCollider)) as SphereCollider;
            if (anim == null || rightCorner == null)
            {
                Log(Level.Warn, "Time trial: the travel book's animator or page corner is missing, no records pages");
                failed = true;
                return false;
            }
            iconSource = relay;
            map = m;
            return true;
        }

        // The prefix of mapPageTurner.Trigger: true when the click is handled here.
        internal bool Turn(mapPageTurner turner)
        {
            if (failed || !active || turner == null || !Found() || map.isTurningPage || turning) { return false; }
            int next;
            var t = BigTimeTrialRules.Pages.Decide(map.pageNumber, spread, turner.rightPage, out next);
            switch (t)
            {
                case BigTimeTrialRules.Pages.Turn.Game:
                    return false;
                case BigTimeTrialRules.Pages.Turn.None:
                    return true;
                case BigTimeTrialRules.Pages.Turn.ToStats:
                    // The game's own turn back from the stamps spread to the stats.
                    spread = 0;
                    Show(0);
                    return false;
            }
            Begin(t, next);
            return true;
        }

        void Begin(BigTimeTrialRules.Pages.Turn t, int next)
        {
            turn = t;
            target = next;
            turning = true;
            started = UnityEngine.Time.time;
            hid = showed = rested = false;
            map.isTurningPage = true;
            switch (t)
            {
                case BigTimeTrialRules.Pages.Turn.FromStats:
                    anim.SetBool("page2FoldHover", false);
                    anim.Play("Page2Turn", 0, 0f);
                    map.pageNumber = 2;
                    break;
                case BigTimeTrialRules.Pages.Turn.Next:
                    anim.SetBool("page3FoldHover", false);
                    anim.Play("Page2Turn", 0, 0f);
                    break;
                case BigTimeTrialRules.Pages.Turn.ToStamps:
                    anim.SetBool("page3FoldHover", false);
                    anim.Play("Page2Turn", 0, 0f);
                    // As the game's turn to the stamps: no corner on the right, and the stamps
                    // come with the game's own coroutine.
                    rightCorner.enabled = false;
                    map.StartCoroutine(map.LastPageGo(2));
                    break;
                case BigTimeTrialRules.Pages.Turn.FromStamps:
                case BigTimeTrialRules.Pages.Turn.Previous:
                    anim.SetBool("page3FoldBackHover", false);
                    anim.Play("Page2TurnBack", 0, 0f);
                    rightCorner.enabled = true;
                    break;
            }
            spread = next;
            Log(Level.Debug, "Time trial: travel book turn " + t + " to records spread " + next);
        }

        internal void Tick(bool on)
        {
            if (failed || generator == null) { return; }
            active = on;
            if (!Found()) { return; }
            if (turning) { Step(); }
            if (!map.isBookOpen)
            {
                // Closing the book shows the routes again next time (MapLogic.Update sets pageNumber 0).
                spread = 0;
                Show(0);
                return;
            }
            if (!turning && map.pageNumber < 2) { spread = 0; }
            if (!on && spread != 0 && !turning)
            {
                // Switched off on a records spread: the stamps, as the game has them there.
                if (spread <= BigTimeTrialRules.Pages.Spreads && map.pageNumber == 2)
                {
                    rightCorner.enabled = false;
                    map.StartCoroutine(map.LastPageGo(2));
                }
                spread = 0;
                Show(0);
                return;
            }
            if (shown != 0)
            {
                if (version != BigTimeTrial.RecordsVersion) { filled = 0; }
                if (filled != shown) { Fill(shown); }
                for (int i = 0; i < 2; i++) { Place(pages[i]); }
            }
        }

        void Step()
        {
            float t = UnityEngine.Time.time - started;
            bool back = turn == BigTimeTrialRules.Pages.Turn.FromStamps || turn == BigTimeTrialRules.Pages.Turn.Previous;
            if (!hid && t >= HideAt)
            {
                hid = true;
                if (turn == BigTimeTrialRules.Pages.Turn.FromStats) { HideStats(); }
                else if (turn == BigTimeTrialRules.Pages.Turn.FromStamps) { HideStamps(); }
                else { Show(0); }
            }
            if (!showed && t >= ShowAt)
            {
                showed = true;
                if (map.isBookOpen && target >= 1 && target <= BigTimeTrialRules.Pages.Spreads) { Show(target); }
            }
            if (back && !rested && t >= RestAt)
            {
                rested = true;
                if (map.isBookOpen) { anim.Play("Page2Static", 0, 0f); }
            }
            if (t >= DoneAt)
            {
                turning = false;
                map.isTurningPage = false;
            }
        }

        // What MapLogic.LastPageGo hides of the stats spread.
        void HideStats()
        {
            Off(map.eventHeader);
            Off(map.eventBody);
            Off(map.statsHeader);
            if (map.stats != null) { foreach (GameObject g in map.stats) { Off(g); } }
        }

        // What MapLogic.Page1Go hides of the stamps spread.
        void HideStamps()
        {
            Off(map.unlockHeader);
            Off(map.unlockIconTitle);
            Off(map.unlockIconDescription);
            Off(map.unlockBigIcon);
            if (map.unlockIcons != null) { foreach (GameObject g in map.unlockIcons) { Off(g); } }
        }

        static void Off(GameObject g)
        {
            if (g != null && g.activeSelf) { g.SetActive(false); }
        }

        void Show(int s)
        {
            if (shown == s) { return; }
            shown = s;
            if (s != 0 && root == null) { Build(); }
            if (root != null && root.activeSelf != (s != 0)) { root.SetActive(s != 0); }
            if (s != 0) { Fill(s); for (int i = 0; i < 2; i++) { Place(pages[i]); } }
        }

        void Build()
        {
            Transform stats = map.statsHeader.transform.parent;
            root = new GameObject(RootName);
            root.layer = stats.gameObject.layer;
            root.transform.parent = stats.parent;
            root.transform.localPosition = stats.localPosition;
            root.transform.localRotation = stats.localRotation;
            root.transform.localScale = stats.localScale;
            for (int i = 0; i < 2; i++)
            {
                var p = new Page { Right = i == 1 };
                p.Title = TextClone(root.transform, "Title" + i);
                pages[i] = p;
            }
            root.SetActive(false);
        }

        TextMesh TextClone(Transform parent, string name)
        {
            var go = UnityEngine.Object.Instantiate(map.statsHeader) as GameObject;
            go.name = name;
            go.transform.parent = parent;
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            go.SetActive(true);
            var text = go.GetComponent(typeof(TextMesh)) as TextMesh;
            text.anchor = TextAnchor.UpperLeft;
            text.alignment = TextAlignment.Left;
            return text;
        }

        // A clone of a route's weather icon, as TimeTrialBook.IconClone: the game's icons stand
        // turned half round, the own drawings face the reader.
        SpriteRenderer IconClone(Transform parent, string name)
        {
            var go = UnityEngine.Object.Instantiate(iconSource.weatherIcon) as GameObject;
            go.name = name;
            go.transform.parent = parent;
            go.SetActive(true);
            return go.GetComponent(typeof(SpriteRenderer)) as SpriteRenderer;
        }

        Row NewRow(Page p, int index)
        {
            var r = new Row { Root = new GameObject("Row" + index) };
            r.Root.layer = root.layer;
            r.Root.transform.parent = root.transform;
            r.Root.transform.localPosition = Vector3.zero;
            r.Root.transform.localRotation = Quaternion.identity;
            r.Root.transform.localScale = Vector3.one;
            Transform t = r.Root.transform;
            r.Length = TextClone(t, "Length");
            r.Time = TextClone(t, "Time");
            r.Open = TextClone(t, "Open");
            r.Open.text = BigTimeTrialRules.Book.OpenText;
            r.Close = TextClone(t, "Close");
            r.Close.text = BigTimeTrialRules.Book.CloseText;
            r.Watch = IconClone(t, "Stopwatch");
            r.Weather = IconClone(t, "Weather");
            r.Road = IconClone(t, "Road");
            r.Traffic = IconClone(t, "Traffic");
            r.Watch.sprite = TimeTrialBook.WatchSprite();
            return r;
        }

        void Fill(int s)
        {
            if (version != BigTimeTrial.RecordsVersion || records == null)
            {
                version = BigTimeTrial.RecordsVersion;
                records = BigTimeTrial.ReadRecords();
            }
            filled = s;
            string km = " " + Language.Get(KmKey, "Inspector_UI");
            IList<BigTimeTrialRules.Record> all = records == null ? null : records.Records;
            foreach (Page p in pages)
            {
                int from, to;
                BigTimeTrialRules.Pages.Leg(s, p.Right, out from, out to);
                p.Title.text = BigTimeTrialRules.Pages.Title(from, to);
                List<BigTimeTrialRules.Pages.Row> rows = BigTimeTrialRules.Pages.Rows(all, from, to);
                while (p.Rows.Count < rows.Count) { p.Rows.Add(NewRow(p, p.Rows.Count)); }
                p.Used = rows.Count;
                for (int i = 0; i < p.Rows.Count; i++)
                {
                    Row r = p.Rows[i];
                    bool used = i < rows.Count;
                    if (r.Root.activeSelf != used) { r.Root.SetActive(used); }
                    if (!used) { continue; }
                    BigTimeTrialRules.Record best = rows[i].Best;
                    r.Length.text = BigTimeTrialRules.Pages.Km(rows[i].Segments).ToString(System.Globalization.CultureInfo.InvariantCulture) + km;
                    r.Time.text = BigTimeTrialRules.Book.TimeText(best);
                    r.HasRecord = best != null;
                    if (best != null)
                    {
                        r.Weather.sprite = TimeTrialBook.Indexed(generator.weatherIcons, best.Group.Weather);
                        r.Road.sprite = TimeTrialBook.Indexed(generator.roadConditionIcons, best.Group.Road);
                        int digit = BigTimeTrialRules.Book.TrafficDigit(best.Group.Traffic);
                        if (digit != r.Digit) { r.Digit = digit; r.Traffic.sprite = TimeTrialBook.TrafficSprite(digit); }
                    }
                }
            }
        }

        // Every frame while shown, so the console's tunables and the texts' meshes apply at once.
        void Place(Page p)
        {
            float[] xs = p.Right ? BigTimeTrialRules.Pages.RightX : BigTimeTrialRules.Pages.LeftX;
            float[] zs = p.Right ? BigTimeTrialRules.Pages.RightZ : BigTimeTrialRules.Pages.LeftZ;
            float start = p.Right ? BigTimeTrialRules.Pages.RightStart : BigTimeTrialRules.Pages.LeftStart;
            Quaternion half = iconSource.weatherIcon.transform.localRotation;
            p.Title.characterSize = BigTimeTrialRules.Pages.TitleSize;
            Put(p.Title.transform, xs, zs, start, BigTimeTrialRules.Pages.TitleY, Quaternion.identity);
            float size = BigTimeTrialRules.Book.TextSize;
            float widest = 0f;
            for (int i = 0; i < p.Used; i++)
            {
                Row r = p.Rows[i];
                r.Length.characterSize = size;
                float min, max, mid;
                TimeTrialBook.Extent(r.Length, size, out min, out max, out mid);
                if (max - min > widest) { widest = max - min; }
            }
            float watch = start + widest + BigTimeTrialRules.Pages.LengthGap + BigTimeTrialRules.Book.IconSize / 2f;
            for (int i = 0; i < p.Used; i++)
            {
                Row r = p.Rows[i];
                float y = BigTimeTrialRules.Pages.FirstRowY - i * BigTimeTrialRules.Pages.RowPitch;
                r.Time.characterSize = size;
                r.Open.characterSize = size;
                r.Close.characterSize = size;
                float lMin, lMid, tMin, tMid, oMin, oMax, oMid, cMin, cMid, unused;
                TimeTrialBook.Extent(r.Length, size, out lMin, out unused, out lMid);
                TimeTrialBook.Extent(r.Time, size, out tMin, out unused, out tMid);
                TimeTrialBook.Extent(r.Open, size, out oMin, out oMax, out oMid);
                TimeTrialBook.Extent(r.Close, size, out cMin, out unused, out cMid);
                // roadConditionIcons[0] (good road) is blank in the game's book: no room is kept for it.
                bool road = r.HasRecord && r.Road.sprite != null && r.Road.sprite != generator.roadConditionIcons[0];
                if (r.Road.enabled != road) { r.Road.enabled = road; }
                if (r.Weather.enabled != r.HasRecord) { r.Weather.enabled = r.HasRecord; }
                if (r.Traffic.enabled != r.HasRecord) { r.Traffic.enabled = r.HasRecord; }
                TimeTrialBook.Shown(r.Open, r.HasRecord);
                TimeTrialBook.Shown(r.Close, r.HasRecord);
                BigTimeTrialRules.Book.Layout l = BigTimeTrialRules.Book.Place(watch, y, tMin, tMid, oMin, oMax, oMid, cMin, cMid, road);
                Put(r.Length.transform, xs, zs, start - lMin, y - lMid, Quaternion.identity);
                Put(r.Time.transform, xs, zs, l.TimeX, l.TimeY, Quaternion.identity);
                Put(r.Open.transform, xs, zs, l.OpenX, l.OpenY, Quaternion.identity);
                Put(r.Close.transform, xs, zs, l.CloseX, l.CloseY, Quaternion.identity);
                PutIcon(r.Watch, xs, zs, l.Watch, l.Y, Quaternion.identity, 1f);
                PutIcon(r.Weather, xs, zs, l.Weather, l.Y, half, 1f);
                PutIcon(r.Road, xs, zs, l.Road, l.Y, half, 1f);
                PutIcon(r.Traffic, xs, zs, l.Traffic, l.Y, Quaternion.identity, BigTimeTrialRules.Book.TrafficScale);
            }
        }

        // At (x, y) on the page: Lift in front of its profile, turned along it.
        static void Put(Transform t, float[] xs, float[] zs, float x, float y, Quaternion own)
        {
            float z = BigTimeTrialRules.Pages.Z(xs, zs, x) - BigTimeTrialRules.Pages.Lift;
            TimeTrialBook.Set(t, new Vector3(x, y, z));
            Quaternion want = Quaternion.Euler(0f, BigTimeTrialRules.Pages.Angle(xs, zs, x), 0f) * own;
            if (t.localRotation != want) { t.localRotation = want; }
        }

        static void PutIcon(SpriteRenderer icon, float[] xs, float[] zs, float x, float y, Quaternion own, float factor)
        {
            Put(icon.transform, xs, zs, x, y, own);
            TimeTrialBook.Icon(icon, x, y, icon.transform.localPosition.z, factor);
        }

        internal string Describe()
        {
            var sb = new StringBuilder("time trial pages: ");
            sb.Append(failed ? "failed" : active ? "on" : "off");
            if (map != null) { sb.Append(", book ").Append(map.isBookOpen ? "open" : "closed").Append(", page ").Append(map.pageNumber); }
            sb.Append(", records spread ").Append(spread).Append(", shown ").Append(shown);
            if (turning) { sb.Append(", turning ").Append(turn).Append(" to ").Append(target); }
            if (rightCorner != null) { sb.Append(", right corner ").Append(rightCorner.enabled ? "on" : "off"); }
            sb.Append("\n  left x ").Append(Join(BigTimeTrialRules.Pages.LeftX)).Append(" z ").Append(Join(BigTimeTrialRules.Pages.LeftZ))
                .Append("; right x ").Append(Join(BigTimeTrialRules.Pages.RightX)).Append(" z ").Append(Join(BigTimeTrialRules.Pages.RightZ));
            sb.Append("\n  lift ").Append(BigTimeTrialRules.Pages.Lift).Append(", start ").Append(BigTimeTrialRules.Pages.LeftStart).Append(" / ").Append(BigTimeTrialRules.Pages.RightStart)
                .Append(", title y ").Append(BigTimeTrialRules.Pages.TitleY).Append(" size ").Append(BigTimeTrialRules.Pages.TitleSize)
                .Append(", rows from ").Append(BigTimeTrialRules.Pages.FirstRowY).Append(" every ").Append(BigTimeTrialRules.Pages.RowPitch)
                .Append(", length gap ").Append(BigTimeTrialRules.Pages.LengthGap);
            for (int i = 0; i < 2; i++)
            {
                Page p = pages[i];
                if (p == null || shown == 0) { continue; }
                sb.Append("\n  ").Append(p.Right ? "right" : "left").Append(" \"").Append(p.Title.text).Append("\":");
                for (int j = 0; j < p.Used; j++)
                {
                    float mn, mx, md;
                    TimeTrialBook.Extent(p.Rows[j].Time, BigTimeTrialRules.Book.TextSize, out mn, out mx, out md);
                    sb.Append(j == 0 ? " " : "; ").Append(p.Rows[j].Length.text).Append(" ").Append(p.Rows[j].Time.text).Append(" (width ").Append((mx - mn).ToString("F1")).Append(")");
                }
            }
            return sb.ToString();
        }

        static string Join(float[] v)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < v.Length; i++) { sb.Append(i == 0 ? "" : ",").Append(v[i]); }
            return sb.ToString();
        }
    }

    // The walls a player sees on a leg with a time trial: a translucent green wall across the road
    // at the start line and a translucent chequered one at the finish line, each a child of its town's
    // hub, so it goes with the hub. They stand on the lines the clock uses (SceneLines: the
    // towns' lines, Berlin's place on the road), have no collider, and are looked for every
    // RefreshSeconds while one is missing (the destination spawns some frames after the route is
    // chosen). BigTimeTrial.TickGates decides which are wanted.
    sealed class TimeTrialGates
    {
        const float RefreshSeconds = 2f;
        const float Height = 6f;
        const float Thickness = 0.2f;
        // Side of one square of the finish pattern (world units).
        const float Square = 1f;
        static readonly Color StartColour = new Color(0.2f, 1f, 0.3f, 0.4f);
        const float PatternAlpha = 0.6f;

        GameObject startWall, finishWall;
        string startKey, finishKey;
        Material startMaterial, finishMaterial;
        float nextSearch;
        bool failed;

        internal void Fail()
        {
            failed = true;
            Remove(ref startWall, ref startKey);
            Remove(ref finishWall, ref finishKey);
        }

        internal void Tick(BigTimeTrialRules.Group group, bool showStart, bool showFinish)
        {
            if (failed) { return; }
            string sk = showStart && group != null ? group.From + "/" + BigTimeTrialRules.StartEdge(group) : null;
            string fk = showFinish && group != null ? group.To + "/" + BigTimeTrialRules.EndEdge(group) : null;
            if (sk != startKey || startWall == null) { Remove(ref startWall, ref startKey); }
            if (fk != finishKey || finishWall == null) { Remove(ref finishWall, ref finishKey); }
            bool needStart = sk != null && startWall == null, needFinish = fk != null && finishWall == null;
            if (!needStart && !needFinish) { return; }
            if (Time.realtimeSinceStartup < nextSearch) { return; }
            nextSearch = Time.realtimeSinceStartup + RefreshSeconds;
            List<BigTimeTrial.TownLine> lines = BigTimeTrial.SceneLines();
            if (needStart)
            {
                BigTimeTrial.TownLine l = lines.Find(x => x.Town == group.From && x.Edge == BigTimeTrialRules.StartEdge(group));
                if (l != null) { startWall = Wall(l, false); startKey = sk; }
            }
            if (needFinish)
            {
                BigTimeTrial.TownLine l = lines.Find(x => x.Town == group.To && x.Edge == BigTimeTrialRules.EndEdge(group));
                if (l != null) { finishWall = Wall(l, true); finishKey = fk; }
            }
        }

        GameObject Wall(BigTimeTrial.TownLine l, bool finish)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "NorasJalopyMods TimeTrial" + (finish ? "Finish " : "Start ") + l.Name;
            var collider = go.GetComponent(typeof(Collider)) as Collider;
            if (collider != null) { UnityEngine.Object.Destroy(collider); }
            var r = go.GetComponent(typeof(Renderer)) as Renderer;
            if (r != null)
            {
                r.castShadows = false;
                r.receiveShadows = false;
                r.material = finish ? FinishMaterial(l.Line.Length) : StartMaterial();
            }
            float x, z, fx, fz;
            l.Line.Middle(out x, out z);
            l.Line.Forward(out fx, out fz);
            go.transform.position = new Vector3(x, l.Y + Height / 2f, z);
            go.transform.rotation = Quaternion.LookRotation(new Vector3(fx, 0f, fz), Vector3.up);
            go.transform.localScale = new Vector3(l.Line.Length, Height, Thickness);
            // Keeps its world place and size under the hub's scale.
            go.transform.parent = l.Hub;
            Log(Level.Info, "Time trial: " + (finish ? "finish" : "start") + " wall at " + l.Name);
            return go;
        }

        Material StartMaterial()
        {
            if (startMaterial == null) { startMaterial = new Material(Shader.Find("Transparent/Diffuse")) { color = StartColour }; }
            return startMaterial;
        }

        // A two-by-two black and white texture, repeated so each square is Square units wide on the
        // cube's long faces; one material per wall, as the repeat follows the wall's length.
        Material FinishMaterial(float length)
        {
            if (finishMaterial == null)
            {
                var tex = new Texture2D(2, 2, TextureFormat.ARGB32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
                Color black = new Color(0f, 0f, 0f, PatternAlpha), white = new Color(1f, 1f, 1f, PatternAlpha);
                tex.SetPixels(new[] { black, white, white, black });
                tex.Apply();
                finishMaterial = new Material(Shader.Find("Transparent/Diffuse")) { color = Color.white, mainTexture = tex };
            }
            var m = new Material(finishMaterial);
            m.mainTextureScale = new Vector2(Mathf.Max(1f, length / (2f * Square)), Height / (2f * Square));
            return m;
        }

        static void Remove(ref GameObject wall, ref string key)
        {
            if (wall != null)
            {
                var r = wall.GetComponent(typeof(Renderer)) as Renderer;
                // The finish walls own their material copy.
                if (r != null && r.sharedMaterial != null && r.sharedMaterial.mainTexture != null) { UnityEngine.Object.Destroy(r.sharedMaterial); }
                UnityEngine.Object.Destroy(wall);
            }
            wall = null;
            key = null;
        }
    }
}
