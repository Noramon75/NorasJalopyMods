using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace NorasJalopyMods
{
    // The entity commands that read a state or set a world value: state parts, pos, time, town,
    // player, route stop, world weather and economy, save, cam.
    internal static partial class DevCommands
    {
        const BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        // "state <part>": the same text as the entity alone.
        static string StatePart(string part)
        {
            switch (part)
            {
                case "player": return PlayerState();
                case "car": return DevCar.Run(new[] { "car" });
                case "route": return DevWorld.Map();
                case "town": return TownState();
                case "time": return TimeState();
                case "money": return MoneyState();
                case "scene":
                    Camera cam = Camera.main;
                    return "scene " + Application.loadedLevelName + " (level " + Application.loadedLevel + "), time scale " + UnityEngine.Time.timeScale.ToString("0.##", CultureInfo.InvariantCulture)
                        + (cam == null ? ", no main camera" : ", camera near " + cam.nearClipPlane.ToString("0.###", CultureInfo.InvariantCulture) + ", far " + cam.farClipPlane.ToString("0", CultureInfo.InvariantCulture) + ", " + Camera.allCamerasCount + " cameras");
                default: return DevHelp.Usage("state");
            }
        }

        // The places "pos get" and "pos list" know besides player, car, and camera: the places of
        // "pos set" (the same search, nothing is moved).
        static readonly string[] PosPlaces = { "gate", "bridge", "border", "segment", "track", "laika", "store", "petrol", "motel", "room", "home", "fan", "stop", "wreck", "crate", "lock", "destination", "dirt", "grass" };
        static readonly string[] PosListed = { "gate", "bridge", "border", "track", "laika", "store", "petrol", "motel", "room", "home", "fan", "stop", "destination", "dirt", "grass" };

        static string Pos(string[] a, string act)
        {
            switch (act)
            {
                case "get": return a.Length > 2 ? PosGet(a) : DevHelp.Usage("pos get");
                case "set": return Teleport(Shift(a), false);
                case "list": return PosList();
                default: return DevHelp.Usage("pos");
            }
        }

        static string PosGet(string[] a)
        {
            string what = a[2].ToLowerInvariant();
            if (what == "player")
            {
                RigidbodyController player = null;
                Player.Controller(ref player);
                return player == null ? "no player" : "player " + At(player.transform.position) + ", heading " + player.transform.eulerAngles.y.ToString("0", CultureInfo.InvariantCulture);
            }
            if (what == "car")
            {
                CarLogic car = Scene.LogicOf(Scene.CarObject());
                Rigidbody body = car == null ? null : Scene.Body(car.transform);
                return body == null ? "no car" : "car " + At(body.position) + ", heading " + body.rotation.eulerAngles.y.ToString("0", CultureInfo.InvariantCulture);
            }
            if (what == "camera")
            {
                Camera cam = Camera.main;
                return cam == null ? "no camera" : "camera " + At(cam.transform.position) + ", heading " + cam.transform.eulerAngles.y.ToString("0", CultureInfo.InvariantCulture)
                    + ", pitch " + Mathf.DeltaAngle(0f, cam.transform.eulerAngles.x).ToString("0", CultureInfo.InvariantCulture);
            }
            if (Array.IndexOf(PosPlaces, what) >= 0)
            {
                var t = new string[a.Length];
                t[0] = "get";
                t[1] = "player";
                Array.Copy(a, 2, t, 2, a.Length - 2);
                return Teleport(t, true);
            }
            string text = string.Join(" ", a, 2, a.Length - 2);
            GameObject go = Named(text, 1);
            if (go == null) { return "no place or object named like " + text; }
            return go.name + " " + At(go.transform.position) + ", heading " + go.transform.eulerAngles.y.ToString("0", CultureInfo.InvariantCulture)
                + ", " + PlayerDistance(go.transform.position).ToString("0", CultureInfo.InvariantCulture) + " units away";
        }

        // Every named place of the scene that "pos set" finds now, with its distance.
        static string PosList()
        {
            var sb = new StringBuilder("places (pos set player|car <place>; also segment, wreck, crate <n>):");
            int found = 0;
            foreach (string place in PosListed)
            {
                string r = Teleport(new[] { "get", "player", place }, true);
                if (!r.StartsWith(place + " at ", StringComparison.Ordinal)) { continue; }
                sb.Append('\n').Append(r);
                found++;
            }
            if (found == 0) { sb.Append("\nnone"); }
            return sb.ToString();
        }

        // The game's day length when the console first changed it (DNC_DayNight.dayCycleInMinutes).
        static float dayMinutes = -1f;

        static string TimeCommand(string[] a, string act)
        {
            if (act == "") { return TimeState(); }
            if (act == "speed") { return TimeSpeed(a); }
            if (act == "session") { return Session(); }
            if (act == "day") { return SetDay(a); }
            float hour;
            if (a.Length != 2 || !float.TryParse(a[1].Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out hour)) { return DevHelp.Usage("time"); }
            return SetTime(hour);
        }

        // "time day <n>": the game's day counter (Director.daysPassed, saved as daysPassed), which the
        // travel book and Weekdays show; the book's text follows at once (Director.UpdateDayUIText).
        static string SetDay(string[] a)
        {
            int day;
            if (a.Length != 3 || !int.TryParse(a[2], NumberStyles.None, CultureInfo.InvariantCulture, out day)) { return DevHelp.Usage("time"); }
            RouteGenerator rg = Scene.Route();
            Director d = rg != null ? rg.GetComponent(typeof(Director)) as Director : null;
            if (d == null) { return "no game scene"; }
            d.daysPassed = day;
            d.UpdateDayUIText();
            return "day " + day + ": " + QolWeekdaysRules.Text(day) + " (saved with the game's next save)";
        }

        // How long the game has run (real time, pauses included), since the dev wake-up of the last
        // load, and since the previous time session: for test runs, whose length is otherwise only
        // guessed (a bundle of cases times each section with it).
        static float lastSession = -1f;

        static string Session()
        {
            float now = Time.realtimeSinceStartup;
            string text = "session " + Clock(now) + " since the game start";
            if (DevConsole.WokeAt >= 0f) { text += ", " + Clock(now - DevConsole.WokeAt) + " since the wake-up (" + Clock(DevConsole.WokeAt) + " start to wake-up)"; }
            if (lastSession >= 0f) { text += "; " + Clock(now - lastSession) + " since the last time session"; }
            lastSession = now;
            return text;
        }

        static string Clock(float seconds)
        {
            int s = (int)seconds;
            return (s / 60) + ":" + (s % 60).ToString("00", CultureInfo.InvariantCulture);
        }

        static DNC_DayNight DayCycle() { return UnityEngine.Object.FindObjectOfType(typeof(DNC_DayNight)) as DNC_DayNight; }

        // The clock and whether it runs: the game stops it itself (DNC_DayNight.isPaused: at 7:30
        // after waking until a route is chosen, and at 23:00); Time of day fixed holds it.
        static string TimeState()
        {
            DNC_DayNight cycle = DayCycle();
            if (cycle == null) { return "no day cycle"; }
            Behaviour driver = cycle.GetComponent(typeof(FixedTimeDriver)) as Behaviour;
            string runs = driver != null && driver.enabled ? "held by Time of day fixed"
                : cycle.isPaused ? "stopped by the game (isPaused)" : "running";
            return "time " + cycle.timeInHours.ToString("0.00", CultureInfo.InvariantCulture) + " h, " + runs + ", a day takes "
                + cycle.dayCycleInMinutes.ToString("0.##", CultureInfo.InvariantCulture) + " real minutes (speed "
                + (dayMinutes > 0f ? (dayMinutes / cycle.dayCycleInMinutes).ToString("0.##", CultureInfo.InvariantCulture) : "1") + "), day " + cycle.GetDaysPassed() + " of the day cycle" + DayCounter();
        }

        static string DayCounter()
        {
            RouteGenerator rg = Scene.Route();
            Director d = rg != null ? rg.GetComponent(typeof(Director)) as Director : null;
            return d == null ? "" : ", day counter " + d.daysPassed + " (" + QolWeekdaysRules.Weekday(d.daysPassed) + ")";
        }

        // "time speed [factor]": the day cycle only (DNC_DayNight advances its clock by 1440 /
        // dayCycleInMinutes game seconds per real second); physics and Time.timeScale stay.
        static string TimeSpeed(string[] a)
        {
            DNC_DayNight cycle = DayCycle();
            if (cycle == null) { return "no day cycle"; }
            if (dayMinutes < 0f) { dayMinutes = cycle.dayCycleInMinutes; }
            if (a.Length < 3) { return TimeState(); }
            float factor;
            if (!float.TryParse(a[2].Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out factor) || factor <= 0f || factor > 1000f) { return "factor above 0, at most 1000 (1: the game's speed)"; }
            cycle.dayCycleInMinutes = dayMinutes / factor;
            return "time speed " + factor.ToString("0.##", CultureInfo.InvariantCulture) + ": a day takes " + cycle.dayCycleInMinutes.ToString("0.##", CultureInfo.InvariantCulture) + " real minutes";
        }

        static string TownState()
        {
            RouteGenerator g = Scene.Route();
            if (g == null) { return "no route generator"; }
            GameObject town = g.spawnedHub != null ? g.spawnedHub : g.startingEnvironment;
            string name = g.routeLevel >= 0 && g.routeLevel < Towns.Length ? Towns[g.routeLevel] : "?";
            return "town " + g.routeLevel + " " + name + ", way " + (g.drivingTowardsHome ? "home" : "out") + ", "
                + (town == null ? "no town object" : town.name + " at " + At(town.transform.position))
                + (g.routeGenerated ? ", route " + g.routeChosen + " chosen" : ", no route chosen");
        }

        static readonly string[] HandNames = { "hand", "slot 2", "slot 3" };

        static string PlayerState()
        {
            RigidbodyController player = null;
            Player.Controller(ref player);
            if (player == null) { return "no player"; }
            mainMenu menu = Camera.main == null ? null : Camera.main.GetComponent(typeof(mainMenu)) as mainMenu;
            var sb = new StringBuilder("player " + At(player.transform.position) + ", heading " + player.transform.eulerAngles.y.ToString("0", CultureInfo.InvariantCulture));
            sb.Append(player.driving ? ", driving" : Player.IsSat(player.seatObj) ? ", seated" : menu != null && menu.isAsleep ? ", in bed" : ", on foot");
            DragRigidbody hands = PlayerHands.Get();
            if (hands != null)
            {
                GameObject[] held = PlayerHands.Held(hands);
                for (int i = 0; i < held.Length && i < HandNames.Length; i++) { sb.Append(", ").Append(HandNames[i]).Append(' ').Append(held[i] == null ? "empty" : held[i].name); }
            }
            return sb.ToString();
        }

        // "player drop": the game's own dropping of every held item (DragRigidbody.DropAllItems).
        static string DropAll()
        {
            DragRigidbody hands = PlayerHands.Get();
            if (hands == null) { return "no hands (the player camera has no DragRigidbody)"; }
            int count = 0;
            foreach (GameObject go in PlayerHands.Held(hands)) { if (go != null) { count++; } }
            hands.DropAllItems();
            return "dropped " + count + " held items";
        }

        // The leg's stop-off: the scrapyard's shelves and gate, else the petrol station.
        static string RouteStop()
        {
            if (UnityEngine.Object.FindObjectOfType(typeof(ScrapYard)) != null) { return DevWorld.Scrapyard(); }
            Shop petrol = null;
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(Shop)))
            {
                if (DevWorld.IsPetrol((Shop)o)) { petrol = (Shop)o; break; }
            }
            if (petrol == null) { return "no stop-off in the scene (no scrapyard, no petrol station)"; }
            return "petrol station " + petrol.transform.root.name + " at " + At(petrol.transform.position) + ", "
                + PlayerDistance(petrol.transform.position).ToString("0", CultureInfo.InvariantCulture) + " units away, cash "
                + petrol.shopCash.ToString("0.##", CultureInfo.InvariantCulture) + " (its goods: shop store near it)";
        }

        static readonly string[] WeatherWords = { "sun", "fog", "rain", "heavy" };

        // "world weather [sun|rain|heavy|fog]". The game applies a route's weather once, when the route
        // is chosen (RouteGenerator.SetWeather: currentWeatherCondition, the lighting transitions,
        // sound, windows, wheel grip, and the rain object at the leg's first segment). Setting it
        // runs SetWeather again with the chosen route's roll and code changed to the wanted weather
        // (the thresholds only for that call); the travel book's icon stays as it was.
        static string Weather(string[] a)
        {
            RouteGenerator g = Scene.Route();
            if (g == null) { return "no route generator"; }
            if (a.Length < 3)
            {
                return "weather " + InfoStrings.Weather(g.currentWeatherCondition) + (g.routeGenerated ? " (route " + g.routeChosen + ")" : " (no route chosen; the game sets it when a route is chosen)");
            }
            int code = Array.IndexOf(WeatherWords, a[2].ToLowerInvariant());
            if (code < 0) { return DevHelp.Usage("world weather"); }
            if (!g.routeGenerated || g.routeChosen < 1 || g.routeChosen > 3) { return "no route chosen: the game sets the weather when a route is chosen (route select)"; }
            FieldInfo roll = typeof(RouteGenerator).GetField("route" + g.routeChosen + "Weather", AnyInstance);
            FieldInfo coded = typeof(RouteGenerator).GetField("route" + g.routeChosen + "WeatherCode", AnyInstance);
            if (roll == null || coded == null) { return "RouteGenerator.route" + g.routeChosen + "Weather or its code not found"; }
            int[] saved = { g.sunChance, g.fogChance, g.lightRainChance, g.heavyRainChance };
            var allowed = new bool[4];
            allowed[code] = true;
            int[] t = CheatWeatherRules.Thresholds(saved, allowed);
            int oldRoll = (int)roll.GetValue(g);
            g.sunChance = t[CheatWeatherRules.Sun];
            g.fogChance = t[CheatWeatherRules.Fog];
            g.lightRainChance = t[CheatWeatherRules.LightRain];
            g.heavyRainChance = t[CheatWeatherRules.HeavyRain];
            roll.SetValue(g, 100);
            coded.SetValue(g, code);
            // SetWeather makes a new rain object for rain without removing an earlier one.
            if (g.rainTarget != null) { UnityEngine.Object.Destroy(g.rainTarget); g.rainTarget = null; }
            string error = null;
            try { g.SetWeather(); }
            catch (Exception e) { error = e.GetType().Name + ": " + e.Message; }
            g.sunChance = saved[0];
            g.fogChance = saved[1];
            g.lightRainChance = saved[2];
            g.heavyRainChance = saved[3];
            roll.SetValue(g, oldRoll);
            return error != null ? "SetWeather threw " + error : "weather " + InfoStrings.Weather(g.currentWeatherCondition) + " on route " + g.routeChosen + (g.rainTarget != null ? ", rain at " + At(g.rainTarget.transform.position) : "");
        }

        // "world economy [1-6]": RouteGenerator.economyState, rolled 1 to 5 for a new trip
        // (GenerateMarketEconomies; 1 to 6 with Fix: Economy state 6 never rolled) and kept in the
        // save. Each state fills the countries' economy number lists (EconomyState1..6), which shops and border posts read when they are made:
        // only those made afterwards follow.
        static string Economy(string[] a)
        {
            RouteGenerator g = Scene.Route();
            if (g == null) { return "no route generator"; }
            if (a.Length < 3) { return "economy " + g.economyState + " (of 1..6)" + DevWorld.EconomySteps(g.economyState); }
            int n;
            if (!int.TryParse(a[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out n) || n < 1 || n > 6) { return DevHelp.Usage("world economy"); }
            int old = g.economyState;
            g.economyState = n;
            switch (n)
            {
                case 1: g.EconomyState1(); break;
                case 2: g.EconomyState2(); break;
                case 3: g.EconomyState3(); break;
                case 4: g.EconomyState4(); break;
                case 5: g.EconomyState5(); break;
                default: g.EconomyState6(); break;
            }
            return "economy " + old + " -> " + n + "; shops and border posts made from now on follow it";
        }

        // "save now": the whole save as the night writes it (mainMenu.SaveData(0), from BedLogic).
        static string SaveNow()
        {
            mainMenu menu = Camera.main == null ? null : Camera.main.GetComponent(typeof(mainMenu)) as mainMenu;
            if (menu == null) { return "no player camera"; }
            try { menu.SaveData(0); }
            catch (Exception e) { return "SaveData threw " + e.GetType().Name + ": " + e.Message; }
            return "saved as at night (mainMenu.SaveData(0))";
        }

        // The game's save folder (Unity's persistentDataPath) and the console's copy of it.
        static string SaveBackupFolder()
        {
            return SettingsFolder.File("dev-save-backup");
        }

        static string SaveBackup()
        {
            string from = Application.persistentDataPath;
            if (!Directory.Exists(from)) { return "no save folder " + from; }
            string to = SaveBackupFolder();
            if (Directory.Exists(to)) { Directory.Delete(to, true); }
            int files = CopyFolder(from, to);
            return "save folder backed up: " + files + " files to " + to;
        }

        // The copy goes back over the save folder, which then holds only its files. The running game
        // keeps what it loaded; the restored save counts from the next load (and a save written
        // before then overwrites it).
        static string SaveRestore()
        {
            string from = SaveBackupFolder();
            if (!Directory.Exists(from)) { return "no backup; save backup first"; }
            string to = Application.persistentDataPath;
            if (Directory.Exists(to)) { Directory.Delete(to, true); }
            int files = CopyFolder(from, to);
            return "save folder restored: " + files + " files; the game reads them at the next load";
        }

        static int CopyFolder(string from, string to)
        {
            Directory.CreateDirectory(to);
            int count = 0;
            foreach (string file in Directory.GetFiles(from)) { File.Copy(file, Path.Combine(to, Path.GetFileName(file)), true); count++; }
            foreach (string dir in Directory.GetDirectories(from)) { count += CopyFolder(dir, Path.Combine(to, Path.GetFileName(dir))); }
            return count;
        }

        static string CamState()
        {
            Camera cam = Camera.main;
            if (cam == null) { return "no camera"; }
            bool parked = camLooks.Count > 0 || camParent != null;
            return "camera " + (parked ? "parked" : "with the player") + " at " + At(cam.transform.position) + ", looking along " + At(cam.transform.forward)
                + ", field of view " + cam.fieldOfView.ToString("0.#", CultureInfo.InvariantCulture);
        }
    }
}
