using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace NorasJalopyMods
{
    // The commands of the debug console (DevConsole). Each returns a short text for the console,
    // the log, and dev-output.txt. Positions are world coordinates, as "state" prints them.
    internal static partial class DevCommands
    {
        internal static string Run(string line)
        {
            string[] a = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            string act = Act(a);
            switch (a[0].ToLowerInvariant())
            {
                case "help": return DevHelp.Text(a);
                case "state": return a.Length > 1 ? StatePart(act) : State();
                case "screenshot": return Screenshot(a.Length > 1 ? a[1] : null);
                // The command line itself is the marker.
                case "log": return "";
                case "pos": return Pos(a, act);
                // The short name of "pos set".
                case "tp": return Teleport(a, false);
                case "time": return TimeCommand(a, act);
                case "town": return a.Length > 1 ? Town((int)Number(a[1])) : TownState();
                case "player": return PlayerCommand(a, act);
                case "car": return CarCommand(a, act);
                case "driver": return Driver(a);
                case "route": return RouteCommand(a, act);
                case "trial": return DevTrial.Run(a);
                case "border": return BorderCommand(a, act);
                case "world": return WorldCommand(a, act);
                case "item": return ItemCommand(a, act);
                case "shop": return ShopCommand(a, act);
                case "fan": return DevFan.Run(a);
                case "money":
                    if (a.Length == 1) { return MoneyState(); }
                    if (a.Length == 3 && act == "pay") { return Pay(Number(a[2])); }
                    return a.Length == 2 ? Money(Number(a[1])) : DevHelp.Usage("money");
                case "save": return SaveCommand(a, act);
                case "obj": return ObjCommand(a, act);
                case "cam": return a.Length == 1 ? CamState() : Cam(act == "at" ? Shift(a) : a);
                case "ui": return UiCommand(a, act);
                case "mod":
                    if (a.Length == 1) { return DevSettings.Mods(new[] { "mods" }); }
                    if (act == "reload") { return DevSettings.Mods(new[] { "mods", "reload" }); }
                    if (act == "list") { return a.Length > 2 ? DevSettings.Mods(new[] { "mods", a[2] }) : DevSettings.Mods(new[] { "mods" }); }
                    if (act == "hardreset") { return DevSettings.HardReset(a); }
                    return DevSettings.Mod(a);
                case "perf":
                    if (act == "stats") { return a.Length > 2 && a[2].ToLowerInvariant() == "print" ? StatsPrint() : Stats(); }
                    if (act == "bench") { return DevBench.Run(Shift(a)); }
                    return DevHelp.Usage("perf");
                case "jit": return act == "code" ? DevCode.Run(Shift(a)) : DevJit.Run(a);
                case "await": return DevAwait.Run(a);
                case "pad": return DevPad.Run(a);
                case "radio": return DevRadio.Run(a);
                default: return "unknown command " + a[0] + "; type help";
            }
        }

        // The action word after the entity, lower case ("" without one).
        static string Act(string[] a) { return a.Length > 1 ? a[1].ToLowerInvariant() : ""; }

        // The words from the action on: "item give kit 2" -> "give kit 2", so that the action's
        // handler sees its own name first, as it did as a command of its own.
        static string[] Shift(string[] a)
        {
            var r = new string[a.Length - 1];
            Array.Copy(a, 1, r, 0, r.Length);
            return r;
        }

        static string PlayerCommand(string[] a, string act)
        {
            switch (act)
            {
                case "": return PlayerState();
                case "getup": return GetUp();
                case "sit": return Sit();
                case "getout": return GetOut();
                case "aim": return a.Length > 2 ? Aim(string.Join(" ", a, 2, a.Length - 2)) : DevHelp.Usage("player aim");
                case "click": return a.Length > 2 ? ClickArgs(Shift(a)) : DevHelp.Usage("player click");
                case "use": return DevCar.Use(Shift(a));
                case "pour": return Pour(a.Length > 2 ? a[2] : "1", a.Length > 3 ? string.Join(" ", a, 3, a.Length - 3) : null);
                case "sleep": return Sleep();
                case "drop": return DropAll();
                default: return DevHelp.Usage("player");
            }
        }

        static string CarCommand(string[] a, string act)
        {
            switch (act)
            {
                case "engine": return DevCar.Engine(Shift(a));
                case "detach": return DevCar.Detach(Shift(a));
                case "attach": return DevCar.Attach(Shift(a));
                case "complete": return DevCarComplete.Complete(Shift(a));
                case "book": return Book(Shift(a));
                case "books": return Books();
                case "cockpit": return Cockpit(a.Length > 2 ? a[2].ToLowerInvariant() : "");
                case "glide": return DevGlide.Run(Shift(a));
                case "jack": return DevJack.Jack(Shift(a));
                case "wheel": return DevJack.Wheel(Shift(a));
                case "drive": return a.Length > 2 && a[2].ToLowerInvariant() == "off" ? DriveOff() : Drive();
                case "view": return View(a.Length > 2 ? a[2].ToLowerInvariant() : "");
                case "speed": return DevCar.Speed(Shift(a));
                case "ahead": return Ahead(a.Length > 2 ? Number(a[2]) : 300f, a.Length > 3 ? Number(a[3]) : 20f);
                case "dump": return MiniLaikaModel.DumpParts(SettingsFolder.File("minilaika-parts.txt"));
                default: return DevCar.Run(a);
            }
        }

        static string RouteCommand(string[] a, string act)
        {
            switch (act)
            {
                case "": return DevWorld.Map();
                case "select": return Route(a.Length > 2 ? (int)Number(a[2]) : 0);
                case "create": return DevRoute.Create(a);
                case "reroll": return DevWorld.Reroll();
                case "segments": return Segments();
                case "wrecks": return DevWorld.Wrecks();
                case "crates": return DevWorld.Crates();
                case "crate": return DevGates.Crate(Shift(a));
                case "stop": return RouteStop();
                case "cleanup": return DevCleanup.Run();
                default: return DevHelp.Usage("route");
            }
        }

        static string BorderCommand(string[] a, string act)
        {
            switch (act)
            {
                case "":
                case "list": return Borders();
                case "zone": return DevBorderZone.Run(Shift(a));
                case "box": return DevBorderZone.Box(Shift(a));
                case "tune": return BorderTune(Shift(a));
                default: return DevHelp.Usage("border");
            }
        }

        static string WorldCommand(string[] a, string act)
        {
            switch (act)
            {
                case "doors": return DevWorld.Doors();
                case "guests": return Guests();
                case "gates": return DevGates.Gates();
                case "gate": return DevGates.Gate(Shift(a));
                case "weather": return Weather(a);
                case "economy": return Economy(a);
                case "track": return DevTrack.Run(Shift(a));
                case "roundabout": return DevRoundabout.Run(Shift(a));
                default: return DevHelp.Usage("world");
            }
        }

        static string ItemCommand(string[] a, string act)
        {
            switch (act)
            {
                case "list": return DevItems.Items(Shift(a));
                case "names": return a.Length > 2 ? DevItems.Give(new[] { "give", "list", string.Join(" ", a, 2, a.Length - 2) }) : DevItems.Give(new[] { "give" });
                case "give": return a.Length > 2 ? DevItems.Give(Shift(a)) : DevHelp.Usage("item give");
                case "hold": return DevItems.Hold(Shift(a));
                case "remove": return DevItems.Remove(Shift(a));
                case "illegal": return DevItems.IllegalList();
                case "notepad": return a.Length > 2 && a[2].ToLowerInvariant() == "ui" ? DevHelp.Usage("item notepad") : DevWorld.Notepad(Shift(a));
                case "sizes": return Sizes(Shift(a));
                case "cabinets": return DevItems.Cabinets();
                case "kitline": return KitLine(Shift(a));
                case "newspaper": return Newspaper(Shift(a));
                default: return DevHelp.Usage("item");
            }
        }

        static string ShopCommand(string[] a, string act)
        {
            switch (act)
            {
                case "": return DevWorld.Shops();
                case "store": return DevWorld.Goods(Shift(a));
                case "laika": return a.Length == 2 ? DevWorld.Catalogue() : DevHelp.Usage("shop laika");
                case "pump":
                    if (a.Length == 2) { return DevWorld.Pump(); }
                    return a.Length == 3 && a[2].ToLowerInvariant() == "fill" ? DevWorld.PumpFill() : DevHelp.Usage("shop pump");
                default: return DevHelp.Usage("shop");
            }
        }

        static string SaveCommand(string[] a, string act)
        {
            switch (act)
            {
                case "key": return Es2(Shift(a));
                case "lists": return SaveLists(a.Length > 2 ? a[2] : "");
                case "inventory": return SaveInventory();
                case "now": return SaveNow();
                case "backup": return SaveBackup();
                case "restore": return SaveRestore();
                default: return DevHelp.Usage("save");
            }
        }

        static string ObjCommand(string[] a, string act)
        {
            switch (act)
            {
                case "find": return a.Length > 2 ? Find(a[2]) : DevHelp.Usage("obj find");
                case "inspect": return a.Length > 2 ? Inspect(a[2], a.Length > 3 ? Math.Max(1, (int)Number(a[3])) : 1) : DevHelp.Usage("obj inspect");
                case "tree": return a.Length > 2 ? Tree(a[2], a.Length > 3 ? (int)Number(a[3]) : 3) : DevHelp.Usage("obj tree");
                case "get": return DevProbe.Get(Shift(a));
                case "set": return DevProbe.Set(Shift(a));
                case "move": return DevProbe.Move(Shift(a));
                case "call": return DevProbe.Call(Shift(a));
                case "watch": return DevProbe.Watch(Shift(a));
                case "submesh": return a.Length > 3 ? Submesh(a[2], a[3]) : DevHelp.Usage("obj submesh");
                case "assets": return DevUi.Assets(Shift(a));
                default: return DevHelp.Usage("obj");
            }
        }

        static string UiCommand(string[] a, string act)
        {
            switch (act)
            {
                case "dump": return DevUi.Dump(Shift(a));
                case "labels": return DevUi.Labels(Shift(a));
                case "click": return DevUi.Click(Shift(a));
                case "notepad": return DevWorld.Notepad(new[] { "notepad", "ui" });
                case "overlay": return DevWorld.Overlay();
                case "hud": return Hud(Shift(a));
                case "dialogs": return Dialogs(Shift(a));
                default: return DevHelp.Usage("ui");
            }
        }

        // "driver": the Laika driver's pose; "driver <action> ...": the arms and grip, for tuning.
        static string Driver(string[] a)
        {
            if (a.Length == 1)
            {
                LaikaDriverSeat seat = UnityEngine.Object.FindObjectOfType(typeof(LaikaDriverSeat)) as LaikaDriverSeat;
                return seat == null ? "no Laika driver" : seat.PoseReport();
            }
            if (a.Length > 2 && a[1].ToLowerInvariant() == "twist")
            {
                LaikaDriverSeat.HandTwist = Number(a[2]);
                return "driver: hands turned " + a[2] + " degrees about the wheel's axis";
            }
            if (a.Length > 3 && a[1].ToLowerInvariant() == "thumb")
            {
                LaikaDriverSeat.ThumbKnuckle = Number(a[2]);
                LaikaDriverSeat.ThumbJoint = Number(a[3]);
                return "driver: thumb bent " + a[2] + " and " + a[3] + " degrees towards the rim";
            }
            if (a.Length > 2 && a[1].ToLowerInvariant() == "elbow")
            {
                LaikaDriverSeat.ElbowTurn = Number(a[2]);
                return "driver: elbows turned " + a[2] + " degrees outwards about the shoulder-wrist line";
            }
            if (a.Length > 2 && a[1].ToLowerInvariant() == "grip")
            {
                LaikaDriverSeat.GripAngle = Number(a[2]);
                return "driver: grip " + a[2] + " degrees above the horizontal";
            }
            if (a.Length > 2 && a[1].ToLowerInvariant() == "short")
            {
                LaikaDriverSeat.WristShort = Number(a[2]);
                return "driver: wrist " + a[2] + " hand lengths short of the rim";
            }
            if (a.Length > 3 && a[1].ToLowerInvariant() == "curl")
            {
                LaikaDriverSeat.CurlKnuckle = Number(a[2]);
                LaikaDriverSeat.CurlFinger = Number(a[3]);
                return "driver: fingers curled " + a[2] + " / " + a[3] + " degrees";
            }
            return a.Length > 2 && a[1].ToLowerInvariant() == "arm" ? DriverArm(a[2]) : DevHelp.Usage("driver");
        }

        static string State()
        {
            var sb = new StringBuilder();
            sb.Append("scene ").Append(Application.loadedLevelName).Append(", time scale ").Append(Time.timeScale.ToString("0.##", CultureInfo.InvariantCulture));
            RigidbodyController player = null;
            Player.Controller(ref player);
            if (player != null)
            {
                sb.Append("\nplayer ").Append(At(player.transform.position)).Append(player.driving ? ", driving" : Player.IsSat(player.seatObj) ? ", seated" : ", on foot");
            }
            CarLogic car = Scene.LogicOf(Scene.CarObject());
            if (car != null)
            {
                Rigidbody body = Scene.Body(car.transform);
                sb.Append("\ncar ").Append(At(body != null ? body.position : car.transform.position));
                CarControleScript control = DevCar.Control(car);
                if (control != null) { sb.Append(", speed ").Append(control.currentSpeed.ToString("0.#", CultureInfo.InvariantCulture)); }
                sb.Append(car.engineOn ? ", engine on" : ", engine off");
            }
            RouteGenerator g = Scene.Route();
            if (g != null)
            {
                sb.Append("\nroute level ").Append(g.routeLevel).Append(g.drivingTowardsHome ? " (home)" : " (out)")
                    .Append(", route ").Append(g.routeGenerated ? "chosen " + g.routeChosen + ", " + g.routeChosenLength + " segments" : "not chosen")
                    .Append(", weather ").Append(InfoStrings.Weather(g.currentWeatherCondition))
                    .Append(", town ").Append(g.spawnedHub != null ? g.spawnedHub.name + " " + At(g.spawnedHub.transform.position) : g.startingEnvironment != null ? g.startingEnvironment.name + " " + At(g.startingEnvironment.transform.position) : "-");
            }
            Wallet wallet = UnityEngine.Object.FindObjectOfType(typeof(Wallet)) as Wallet;
            if (wallet != null) { sb.Append("\nmoney ").Append(wallet.totalWealth.ToString("0.##", CultureInfo.InvariantCulture)); }
            DNC_DayNight cycle = UnityEngine.Object.FindObjectOfType(typeof(DNC_DayNight)) as DNC_DayNight;
            if (cycle != null) { sb.Append("\ntime ").Append(cycle.timeInHours.ToString("0.00", CultureInfo.InvariantCulture)).Append(" h"); }
            Camera cam = Camera.main;
            if (cam != null) { sb.Append("\ncamera near ").Append(cam.nearClipPlane.ToString("0.###", CultureInfo.InvariantCulture)).Append(", far ").Append(cam.farClipPlane.ToString("0", CultureInfo.InvariantCulture)).Append(", ").Append(Camera.allCamerasCount).Append(" cameras"); }
            return sb.ToString();
        }

        static string Screenshot(string name)
        {
            string dir = SettingsFolder.File("screens");
            Directory.CreateDirectory(dir);
            string file = Path.Combine(dir, (string.IsNullOrEmpty(name) ? "shot-" + DateTime.Now.ToString("HHmmss") : name) + ".png");
            // Written at the end of the frame, after the GUI: the test status label is kept out of it.
            DevTestStatus.HideForScreenshot();
            Application.CaptureScreenshot(file);
            return "screenshot " + file;
        }

        // A town by its route level (0..6) or the start of its name ("malko").
        static int TownCode(string text)
        {
            int n;
            if (int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out n)) { return n >= 0 && n <= 6 ? n : -1; }
            for (int i = 0; i <= 6; i++)
            {
                if (InfoStrings.Town(i).Replace(" ", "").StartsWith(text, StringComparison.OrdinalIgnoreCase)) { return i; }
            }
            return -1;
        }

        // "tp <who> <place>" (a[0] is "tp" or "set"). dry: only where the place is, for "pos get" and
        // "pos list"; nothing is moved.
        static string Teleport(string[] a, bool dry)
        {
            if (a.Length < 3) { return DevHelp.Usage("pos set"); }
            string who = a[1].ToLowerInvariant();
            RigidbodyController player = null;
            Player.Controller(ref player);
            CarLogic car = Scene.LogicOf(Scene.CarObject());
            Rigidbody carBody = car == null ? null : Scene.Body(car.transform);
            Vector3 target;
            // A heading for the car where the place has one (FrameHolder's forward is the car's).
            Quaternion? heading = null;
            // Details of how the place was found, appended to the result.
            string note = "";
            // Run once the car has settled at its new place.
            Action afterSettle = null;
            // Where the player looks after a place with a counter or an object.
            Vector3? face = null;
            string to = a[2].ToLowerInvariant();
            if (to == "car")
            {
                if (carBody == null) { return "no car"; }
                // Clear of the car on the driver's side: from its middle towards the driver's seat (the
                // car model's axes do not tell its sides), past the car's own size. The uncle waits at
                // the passenger side, and within 5 m of him Scene1_Logic starts his introduction, whose
                // question pauses the game (Time.timeScale 0).
                Bounds b = CarBounds(carBody);
                Vector3 away = car != null && car.playerSeat != null ? car.playerSeat.transform.position - b.center
                    : player != null ? player.transform.position - b.center : Vector3.forward;
                away.y = 0f;
                if (away.sqrMagnitude < 0.01f) { away = Vector3.forward; }
                target = b.center + away.normalized * (CarSize(carBody) + 1.5f);
            }
            else if (to == "player")
            {
                if (player == null) { return "no player"; }
                Vector3 ahead = player.transform.forward;
                ahead.y = 0f;
                // In front of the player, past the car's own size, so that it does not land on him.
                float clear = carBody == null ? 5f : CarSize(carBody) + 1.5f;
                target = player.transform.position + ahead.normalized * clear + Vector3.up * 0.5f;
            }
            else if (to == "gate")
            {
                // The town's gate is its exit towards home; the game opens it only for a route home.
                GameObject gate = TownGate();
                if (gate == null) { return "no town gate"; }
                target = TownSide(gate.transform.position, 8f);
            }
            else if (to == "bridge")
            {
                // A long straight for driving tests: the bridge on the way onwards (the Danube bridge
                // behind the border post at Sturovo, "CSFR_Bridge"). The car stands in the onward
                // lane of the border post (as for "border"), moved along the road to 15 units past
                // the bridge's near end, at the road's height (the bridge's own bounds include its
                // piers and the road below it).
                BorderLogic post = OnwardBorder(out note);
                if (post == null) { return "no border post onwards here (the bridge behind the border is at Sturovo)"; }
                Vector3 window = post.windowRelay != null ? post.windowRelay.transform.position : post.transform.position;
                Vector3 onwards = PostAxis(post.transform, window - TownSide(window, 1f));
                Vector3 right = Vector3.Cross(Vector3.up, onwards);
                Collider trigger = post.collider != null && post.collider.isTrigger ? post.collider : null;
                float lane = trigger != null ? Math.Max(Vector3.Dot(trigger.bounds.center - window, right), BorderSideOffset) : BorderSideOffset;
                float near = float.MaxValue, far = float.MinValue;
                Transform deck = null;
                foreach (GameObject go in UnityEngine.Object.FindObjectsOfType(typeof(GameObject)))
                {
                    if (go.name.IndexOf("bridge", StringComparison.OrdinalIgnoreCase) < 0 || go.transform.root.name.StartsWith("NorasJalopyMods", StringComparison.Ordinal)) { continue; }
                    if (deck == null) { deck = go.transform; }
                    foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
                    {
                        Bounds b = r.bounds;
                        foreach (Vector3 corner in new[] { b.min, b.max, new Vector3(b.min.x, b.min.y, b.max.z), new Vector3(b.max.x, b.min.y, b.min.z) })
                        {
                            float along = Vector3.Dot(corner - window, onwards);
                            if (along > 0f) { near = Math.Min(near, along); far = Math.Max(far, along); }
                        }
                    }
                }
                if (near == float.MaxValue) { return "no bridge ahead of the border post"; }
                // Along the bridge's own axis (the post's can be off by a little, and the car then
                // ran into the kerb), and a little left of the lane's middle: the car pulls to the
                // right when it starts.
                Vector3 axis = deck != null ? PostAxis(deck, onwards) : onwards;
                target = window + right * (lane - BridgeLeft) + onwards * (near + 15f);
                onwards = axis;
                target.y = trigger != null ? trigger.bounds.min.y + 0.5f : window.y - 3f;
                heading = Quaternion.LookRotation(onwards, Vector3.up);
                note += ", bridge from " + near.ToString("0", CultureInfo.InvariantCulture) + " to " + far.ToString("0", CultureInfo.InvariantCulture) + " units past the window";
            }
            else if (to == "border")
            {
                // The border post onwards (every town but Istanbul has two: BorderLogicReturn in the
                // lane home, BorderLogic in the lane onwards). The car stands beside the guard's booth,
                // facing away from the town, with the driver's seat level with the guard's window
                // (BorderLogic.windowRelay, which the papers are handed to) and its booth side
                // BoothGap from the booth: the booth's face is where horizontal rays from the lane
                // first meet it (BoothFace; the booths differ, some have a raised island or a part
                // that sticks out). The car is first put a safe distance away (its half width is
                // only known once it stands turned), then moved sideways to the exact gap. The
                // post's trigger (whose OnTriggerEnter starts "papers please") lies a few metres
                // past the window; if the car does not reach into it, the game's own trigger call
                // is made once the car has settled.
                // "border home": the homebound post (BorderLogic.isReturnBorder), facing the town. Its
                // trigger checks in both directions: on the way home (RouteGenerator.drivingTowardsHome,
                // set by a route home: route create 1 ...) through DrivingBackTrigger, otherwise like
                // an onward post while the border is open.
                // "border out" names the onward post explicitly; without a word it is the same.
                string way = a.Length >= 4 ? a[3].ToLowerInvariant() : "out";
                if (way != "out" && way != "home") { return "tp border out|home: unknown way " + a[3]; }
                bool back = way == "home";
                BorderLogic border = back ? ReturnBorder(out note) : OnwardBorder(out note);
                if (border == null) { return back ? "no homebound border post in this town (Berlin has none)" : "no border in this town"; }
                Vector3 window = border.windowRelay != null ? border.windowRelay.transform.position : border.transform.position;
                Vector3 onwards = back ? PostAxis(border.transform, TownSide(window, 1f) - window) : PostAxis(border.transform, window - TownSide(window, 1f));
                Vector3 right = Vector3.Cross(Vector3.up, onwards);
                // "right" points from the window into the lane, towards the barrier; a homebound
                // booth can stand right of the lane, and the car's right side is then beside it.
                HelperBorderBoxes.Frame frame = HelperBorderBoxes.Of(border);
                if (frame != null && Vector3.Dot(new Vector3(frame.gx, window.y, frame.gz) - window, right) < 0f) { right = -right; }
                Collider trigger = border.collider != null && border.collider.isTrigger ? border.collider : null;
                float road = trigger != null ? trigger.bounds.min.y : window.y - 3.2f;
                string faceName;
                float booth = BoothFace(window, right, onwards, road, carBody, player == null ? null : player.transform, out faceName);
                float lane = booth + BoothGap + CarHalfWidthMax;
                heading = Quaternion.LookRotation(onwards, Vector3.up);
                target = window + right * lane;
                if (carBody != null && who == "car")
                {
                    // Offsets of the car's middle and of the driver's seat from the car's origin, turned
                    // to the new heading.
                    Quaternion turn = heading.Value * Quaternion.Inverse(carBody.rotation);
                    Vector3 middle = turn * (CarBounds(carBody).center - carBody.position);
                    Vector3 seat = car.playerSeat != null ? turn * (car.playerSeat.transform.position - carBody.position) : Vector3.zero;
                    target -= right * Vector3.Dot(middle, right) + onwards * Vector3.Dot(seat, onwards);
                    afterSettle = () => FitToBooth(border, trigger, car, carBody, window, right, onwards, booth);
                }
                // Ground searched from just above the post's floor, below its roofs.
                if (trigger != null) { target.y = trigger.bounds.min.y + 0.5f; }
                note += ", booth face " + booth.ToString("0.00", CultureInfo.InvariantCulture) + " from the window into the lane (" + faceName + ")";

            }
            else if (to == "borderbox")
            {
                // A place at the post's boxes (HelperBorderBoxes), from the post's own data: the car on
                // the drive line (DevBorderZone.DriveSide), the player on the zone box's middle line; the
                // zone box starts at the booth's window plane, so neither place lies in the booth.
                // <where> is a distance along the driving direction from the gate: inside (1 m inside the
                // zone box's rear edge), behind (2 m outside it), farbehind (10 m outside it), window,
                // gate, ahead (2 m beyond the zone box's far edge). The player faces the driving direction.
                string where = a.Length >= 4 ? a[3].ToLowerInvariant() : "";
                // The post is the one nearest the player, onward or homebound.
                BorderLogic post = DevBorderZone.Nearest();
                if (post == null) { return "no border post here"; }
                HelperBorderBoxes.Frame frame = HelperBorderBoxes.Of(post);
                if (frame == null) { return "the border post has no gate"; }
                note = ", post " + frame.key;
                float along;
                if (!DevBorderZone.PlaceAlong(frame, where, out along)) { return DevHelp.Usage("pos set"); }
                Vector3 onwards = new Vector3(frame.nx, 0f, frame.nz);
                Vector3 left = new Vector3(-frame.nz, 0f, frame.nx);
                // The car's middle on the drive line (DevBorderZone.DriveSide); the player on the zone box's middle line.
                float middle = 0f, half = 0f;
                bool driven = who == "car" && carBody != null;
                if (driven) { CarAcross(carBody, out middle, out half); }
                float side = driven ? DevBorderZone.DriveSide(post, frame, half) : frame.LaneMiddle;
                // The car's origin: its middle lies "middle" along its right axis, which is -left once it faces onwards.
                target = new Vector3(frame.gx, frame.gy, frame.gz) + onwards * along + left * (side + middle);
                Collider trigger = post.collider != null && post.collider.isTrigger ? post.collider : null;
                if (trigger != null) { target.y = trigger.bounds.min.y + 0.5f; }
                heading = Quaternion.LookRotation(onwards, Vector3.up);
                face = target + onwards * 10f;
                note += ", " + where + " " + (along / 2.5f).ToString("0.0", CultureInfo.InvariantCulture) + " m along the driving direction from the gate"
                    + (driven ? ", car's middle at side " + DevBorderZone.M(side) + " m (the trigger's half on the lane side; zone box middle " + DevBorderZone.M(frame.LaneMiddle) + ")" : "");
            }
            else if ((to == "segment" && a.Length >= 4) || (to == "dirt" && DirtSegment() > 0))
            {
                var list = SegmentList();
                // "dirt": the first piece of the dirt road with ruts (road width class 0, prefab names
                // like CSFR_0-0_02), where CarLogic's ground ray meets the Dirt colliders.
                int n = to == "dirt" ? DirtSegment() : (int)Number(a[3]);
                if (to == "dirt") { note = ", dirt-road piece " + list[n - 1].name + " (segment " + n + ")"; }
                if (n < 1 || n > list.Count) { return "segment 1.." + list.Count; }
                target = list[n - 1].transform.position + Vector3.up * 1.5f;
                // Along the road: towards the next segment (from the previous one for the last).
                Vector3 along = n < list.Count ? list[n].transform.position - list[n - 1].transform.position
                    : n > 1 ? list[n - 1].transform.position - list[n - 2].transform.position : Vector3.zero;
                along.y = 0f;
                if (along.sqrMagnitude > 1f) { heading = Quaternion.LookRotation(along.normalized, Vector3.up); }
            }
            else if (to == "track")
            {
                Quaternion along;
                if (!DevTrack.Start(who == "player", out target, out along)) { return "no test track; build one with world track oval <ground> <length> <angle>"; }
                heading = along;
            }
            else if (to == "roundabout")
            {
                Quaternion along;
                if (!DevRoundabout.Start(who == "player", out target, out along)) { return "no test roundabout; build one with world roundabout 2-2|2-3"; }
                heading = along;
            }
            else if (to == "trial")
            {
                // "trial out|home start|finish <town>": Time trial's lines (BigTimeTrial.TestPlace), a
                // few metres before a town's start or finish line of that direction, facing it.
                string way = a.Length == 6 ? a[3].ToLowerInvariant() : "", line = a.Length == 6 ? a[4].ToLowerInvariant() : "";
                if ((way != "out" && way != "home") || (line != "start" && line != "finish")) { return "tp " + who + " trial out|home start|finish <town>"; }
                int town = TownCode(a[5]);
                if (town < 0) { return "town: berlin, dresden, sturovo, letenye, dubrovnik, malko, istanbul, or 0..6"; }
                bool home = way == "home";
                Quaternion along;
                string error;
                if (!BigTimeTrial.TestPlace(line == "start", town, home, out target, out along, out error)) { return error; }
                heading = along;
                note = ", " + line + " " + InfoStrings.Town(town) + (home ? " homebound" : " outbound");
            }
            else if (Array.IndexOf(DevPlaces.Names, to) >= 0)
            {
                // The shops, the motel, the stop-off, wrecks, crates, the town ahead (DevPlaces).
                string error;
                Vector3 from = player != null ? player.transform.position : carBody != null ? carBody.position : Vector3.zero;
                if (!DevPlaces.Find(to, who, a, from, out target, out face, out heading, out note, out error)) { return error; }
            }
            else if (a.Length >= 5)
            {
                target = new Vector3(Number(a[2]), Number(a[3]), Number(a[4]));
            }
            else { return DevHelp.Usage("pos set"); }

            if (dry)
            {
                return to + " at " + At(target) + (heading.HasValue ? ", heading " + heading.Value.eulerAngles.y.ToString("0", CultureInfo.InvariantCulture) : "")
                    + ", " + PlayerDistance(target).ToString("0", CultureInfo.InvariantCulture) + " units away" + note;
            }
            if (who == "player")
            {
                if (player == null) { return "no player"; }
                if (player.driving || Player.IsSat(player.seatObj)) { return "the player sits in the car; player getout first"; }
                if (!DevAwait.InControl(player)) { return "the player is still getting out (the exit tween would undo the move); await out first"; }
                string ground;
                target = OnGround(target, player.transform, 1f, carBody == null ? null : carBody.transform, out ground);
                Move(player.transform, player.rigidbody, target);
                if (face.HasValue)
                {
                    // Turned about the vertical to the place's counter or object.
                    Vector3 look = face.Value - target;
                    look.y = 0f;
                    if (look.sqrMagnitude > 0.01f) { player.transform.rotation = Quaternion.LookRotation(look, Vector3.up); }
                }
                return "player at " + At(target) + note;
            }
            if (who == "car")
            {
                if (carBody == null) { return "no car"; }
                // The car's origin sits well above its wheels: lift it by that height plus a little,
                // so that no wheel starts below the road (it fell through otherwise). Measured along
                // the car's own up axis, as it is put upright: a car on its side or roof would
                // otherwise give the height of its roof and start inside the ground.
                float lift = LowestBelowOrigin(carBody) + 0.3f;
                string ground;
                target = OnGround(target, carBody.transform, lift, player == null ? null : player.transform, out ground);
                if (ground == "none") { return "no ground below " + At(target) + note; }
                note += ", ground " + ground;
                // Upright: the car keeps only its heading (FrameHolder is turned only about the vertical).
                Quaternion upright = heading ?? Quaternion.Euler(0f, carBody.rotation.eulerAngles.y, 0f);
                if (DevConsole.Instance == null) { return "no console object"; }
                DevConsole.Instance.StartCoroutine(SettleCar(carBody, target, upright, afterSettle));
                return "car at " + At(target) + note;
            }
            return DevHelp.Usage("pos set");
        }

        // The main camera parked at a point, looking at another, for screenshots; mouse look is off
        // meanwhile. "cam off" puts it back.
        static Transform camParent;
        static Vector3 camLocalPosition;
        static Quaternion camLocalRotation;
        static readonly System.Collections.Generic.List<Behaviour> camLooks = new System.Collections.Generic.List<Behaviour>();

        // dialogs <seconds> | dialogs off: finished dialog lines continue after that many seconds
        // (Dialogs continue by themselves, whether or not the mod is on), so tests do not wait for clicks.
        static string Dialogs(string[] a)
        {
            if (a.Length < 2) { return QolAutoDialogs.TestWait < 0f ? "dialogs: as the mods say" : "dialogs: lines continue after " + QolAutoDialogs.TestWait.ToString("0.0#", CultureInfo.InvariantCulture) + " s"; }
            if (a[1].ToLowerInvariant() == "off") { QolAutoDialogs.TestWait = -1f; return "dialogs: as the mods say"; }
            QolAutoDialogs.TestWait = Math.Max(0f, Number(a[1]));
            return "dialogs: lines continue after " + QolAutoDialogs.TestWait.ToString("0.0#", CultureInfo.InvariantCulture) + " s";
        }

        static Vector3 camUp = Vector3.up;

        // driver arm left|right|none: hides one arm of the Laika driver (with its hand), to judge
        // the other one's grip on the steering wheel.
        static string DriverArm(string side)
        {
            switch (side.ToLowerInvariant())
            {
                case "left": LaikaDriverSeat.HiddenArm = 1; return "driver: left arm hidden";
                case "right": LaikaDriverSeat.HiddenArm = 2; return "driver: right arm hidden";
                case "none": LaikaDriverSeat.HiddenArm = 0; return "driver: both arms shown";
                default: return DevHelp.Usage("driver");
            }
        }

        static string Cam(string[] a)
        {
            Camera cam = Camera.main;
            if (cam == null) { return "no camera"; }
            if (a.Length == 2 && a[1].ToLowerInvariant() == "off")
            {
                if (camLooks.Count == 0 && camParent == null) { return "the camera is not parked"; }
                DevCamHold held = cam.GetComponent(typeof(DevCamHold)) as DevCamHold;
                if (held != null) { UnityEngine.Object.Destroy(held); }
                cam.transform.parent = camParent;
                cam.transform.localPosition = camLocalPosition;
                cam.transform.localRotation = camLocalRotation;
                foreach (Behaviour b in camLooks) { if (b != null) { b.enabled = true; } }
                camLooks.Clear();
                camParent = null;
                return "camera back";
            }
            Vector3 at, target;
            if (a.Length == 7)
            {
                at = new Vector3(Number(a[1]), Number(a[2]), Number(a[3]));
                target = new Vector3(Number(a[4]), Number(a[5]), Number(a[6]));
            }
            else if (a.Length >= 3 && a[1].ToLowerInvariant() == "on")
            {
                // cam on <name> [factor]: the object (exact name) from the camera's side, at factor
                // times the size of its renderers' bounds (default 3).
                GameObject go = GameObject.Find(a[2]);
                if (go == null) { return "no active object named " + a[2]; }
                Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
                if (renderers.Length == 0) { return a[2] + " has no renderer"; }
                Bounds b = renderers[0].bounds;
                foreach (Renderer r in renderers) { b.Encapsulate(r.bounds); }
                float factor = a.Length > 3 ? Number(a[3]) : 3f;
                Vector3 from = cam.transform.position - b.center;
                if (from.sqrMagnitude < 1e-6f) { from = Vector3.back; }
                target = b.center;
                at = b.center + from.normalized * Mathf.Max(b.size.magnitude * factor, 0.3f);
            }
            else if (a.Length >= 4 && a[1].ToLowerInvariant() == "car")
            {
                // cam car <name> <front|back|left|right|top|below> [distance]: the object of that
                // name in the player's car, seen along the car's own axes (FrameHolder: x right,
                // y up, z front) from that side, distance in world units (default 2).
                GameObject carObject = Scene.CarObject();
                Transform holder = carObject == null || carObject.transform.parent == null ? null : carObject.transform.parent.parent;
                if (holder == null) { return "no car"; }
                Transform part = null;
                foreach (Transform t in holder.GetComponentsInChildren<Transform>(true)) { if (t.name == a[2]) { part = t; break; } }
                if (part == null) { return "no part named " + a[2] + " in the car"; }
                Vector3 dir;
                switch (a[3].ToLowerInvariant())
                {
                    case "front": dir = holder.forward; break;
                    case "back": dir = -holder.forward; break;
                    case "left": dir = -holder.right; break;
                    case "right": dir = holder.right; break;
                    case "top": dir = holder.up; break;
                    case "below": dir = -holder.up; break;
                    // Along the part's own forward axis (the steering wheel's turning axis), both ways.
                    case "axis": dir = part.forward; break;
                    case "-axis": dir = -part.forward; break;
                    default: return DevHelp.Usage("cam");
                }
                float distance = a.Length > 4 ? Number(a[4]) : 2f;
                // The middle of what is drawn (the steering wheel's pivot sits on its column), raised
                // to its top edge along the car's up: the side views look level across the part's
                // top, the views from above and below straight at its middle.
                Vector3 centre = part.position;
                float top = 0f;
                Renderer[] drawn = part.GetComponentsInChildren<Renderer>();
                if (drawn.Length > 0)
                {
                    Bounds b = drawn[0].bounds;
                    foreach (Renderer r in drawn) { b.Encapsulate(r.bounds); }
                    centre = b.center;
                    Vector3 e = b.extents;
                    Vector3 u = holder.up;
                    top = Mathf.Abs(u.x) * e.x + Mathf.Abs(u.y) * e.y + Mathf.Abs(u.z) * e.z;
                }
                bool vertical = Mathf.Abs(Vector3.Dot(dir, holder.up)) > 0.9f;
                target = vertical ? centre : centre + holder.up * top;
                at = target + dir * distance;
                camUp = vertical ? holder.forward : holder.up;
            }
            else { return DevHelp.Usage("cam"); }
            if (camLooks.Count == 0 && camParent == null)
            {
                camParent = cam.transform.parent;
                camLocalPosition = cam.transform.localPosition;
                camLocalRotation = cam.transform.localRotation;
                foreach (Behaviour b in UnityEngine.Object.FindObjectsOfType(typeof(Behaviour)))
                {
                    if (b.enabled && b.GetType().Name == "MouseLook") { b.enabled = false; camLooks.Add(b); }
                }
                // The camera stays the player's child: RigidbodyController.FixedUpdate reads
                // _camera.transform.parent every step and throws without it. DevCamHold sets the
                // world pose every frame, so the player's movement does not carry it.
            }
            cam.transform.position = at;
            cam.transform.rotation = Quaternion.LookRotation(target - at, camUp);
            camUp = Vector3.up;
            // While driving the game turns the camera back every frame; the pose is set again
            // right before the camera renders.
            DevCamHold hold = cam.GetComponent(typeof(DevCamHold)) as DevCamHold;
            if (hold == null) { hold = cam.gameObject.AddComponent(typeof(DevCamHold)) as DevCamHold; }
            hold.Position = cam.transform.position;
            hold.Rotation = cam.transform.rotation;
            return "camera at " + At(at) + " looking at " + At(target);
        }

        // The player's click on the nearest active object whose name contains the text, within
        // 30 units: the message the game's click sends (DragRigidbody sends "Trigger" to most
        // switches, doors, lids, seats, and the steering wheel; some use another method, such as
        // the border window's "ActionRelay").
        // click <name> [n] [method]: n picks the nth nearest match (1 = nearest).
        static string ClickArgs(string[] a)
        {
            int n = 1;
            string method = "Trigger";
            string script = null;
            for (int i = 2; i < a.Length; i++)
            {
                int parsed;
                string word = a[i].ToLowerInvariant();
                if (int.TryParse(a[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed)) { n = Math.Max(1, parsed); }
                else if (word == "door") { script = "DoorLogic"; }
                else if (word == "inventory") { script = "InventoryLogic"; }
                else { method = a[i]; }
            }
            return Click(a[1], method, n, script);
        }

        // The click on the nearest bed (BedLogic.Trigger), wherever it stands: the motel room's bed
        // is usually farther than the 30 units of "player click". Only a bed the player could click:
        // the game removes a bed's collider after its night and the home bed's at route level 0
        // (BedLogic's start). A night in such a bed destroys the area the player stands in, the
        // camera with it (BedLogic.Trigger destroys RouteGenerator.startingEnvironment, which is
        // then the bed's own area).
        static string Sleep()
        {
            RigidbodyController player = null;
            Player.Controller(ref player);
            Vector3 from = player != null ? player.transform.position : Vector3.zero;
            BedLogic best = null;
            int closed = 0;
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(BedLogic)))
            {
                BedLogic bed = (BedLogic)o;
                if (bed.GetComponent(typeof(BoxCollider)) == null) { closed++; continue; }
                if (best == null || (bed.transform.position - from).sqrMagnitude < (best.transform.position - from).sqrMagnitude) { best = bed; }
            }
            if (best == null)
            {
                return closed == 0 ? "no bed (BedLogic) in the scene"
                    : "no bed the player could use: " + closed + " bed(s) without a collider (slept in, or the home bed at route level 0)";
            }
            best.SendMessage("Trigger", SendMessageOptions.DontRequireReceiver);
            return "Trigger sent to the bed " + best.name + " at " + At(best.transform.position) + " (" + (best.transform.position - from).magnitude.ToString("0", CultureInfo.InvariantCulture) + " units)";
        }

        // script: only objects with that script (player click Boot door: the boot lid, Boot inventory: its inventory).
        static string Click(string text, string method, int n, string script = null)
        {
            RigidbodyController player = null;
            Player.Controller(ref player);
            Vector3 from = player != null ? player.transform.position : (Camera.main != null ? Camera.main.transform.position : Vector3.zero);
            var matches = new System.Collections.Generic.List<GameObject>();
            foreach (GameObject go in UnityEngine.Object.FindObjectsOfType(typeof(GameObject)))
            {
                if (go.transform.root.name.StartsWith("NorasJalopyMods", StringComparison.Ordinal)) { continue; }
                // By name, or by one of its scripts (click BedLogic: the bed's script is not on "Bed").
                if (go.name.IndexOf(text, StringComparison.OrdinalIgnoreCase) < 0 && !HasScript(go, text)) { continue; }
                if (script != null && !HasScript(go, script)) { continue; }
                if ((go.transform.position - from).sqrMagnitude < 30f * 30f && Answers(go, method)) { matches.Add(go); }
            }
            matches.Sort((x, y) => (x.transform.position - from).sqrMagnitude.CompareTo((y.transform.position - from).sqrMagnitude));
            GameObject best = n <= matches.Count ? matches[n - 1] : null;
            float bestDistance = best == null ? 0f : (best.transform.position - from).sqrMagnitude;
            if (best == null) { return matches.Count + " objects named like " + text + " with a " + method + " method within 30 units (asked for number " + n + ")"; }
            string scripts = "";
            foreach (MonoBehaviour b in best.GetComponents<MonoBehaviour>()) { if (b != null) { scripts += b.GetType().Name + " "; } }
            best.SendMessage(method, SendMessageOptions.DontRequireReceiver);
            return method + " sent to " + best.name + " at " + At(best.transform.position) + " (" + Mathf.Sqrt(bestDistance).ToString("0.0", CultureInfo.InvariantCulture) + " units; scripts " + (scripts.Length > 0 ? scripts.Trim() : "none") + ")";
        }

        static bool HasScript(GameObject go, string type)
        {
            foreach (MonoBehaviour b in go.GetComponents<MonoBehaviour>())
            {
                if (b != null && string.Equals(b.GetType().Name, type, StringComparison.OrdinalIgnoreCase)) { return true; }
            }
            return false;
        }

        // One of the object's scripts has the method (SendMessage reaches any of them).
        static bool Answers(GameObject go, string method)
        {
            foreach (MonoBehaviour b in go.GetComponents<MonoBehaviour>())
            {
                if (b != null && b.GetType().GetMethod(method, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic) != null) { return true; }
            }
            return false;
        }

        // Active game objects whose name contains the text (at most 12): path, position, renderer.
        // The scripts of the nth nearest active object named like the text (exact names before
        // partial ones; not the mods' own objects) with their public fields of simple types (numbers, bools, strings, vectors,
        // and the names of referenced objects), for reading a game state no other command shows.
        static string Inspect(string text, int n)
        {
            GameObject best = Named(text, n);
            if (best == null) { return "no object named like " + text + " (number " + n + ")"; }
            string path = best.name;
            for (Transform t = best.transform.parent; t != null; t = t.parent) { path = t.name + "/" + path; }
            var sb = new StringBuilder(path + " at " + At(best.transform.position) + ", local rotation " + At(best.transform.localEulerAngles) + ", active " + best.activeInHierarchy);
            // Sound: every AudioSource with its 3D settings, and whether the object hears (AudioListener).
            foreach (AudioSource a in best.GetComponents<AudioSource>())
            {
                sb.Append("\nAudioSource").Append(a.enabled ? "" : " (off)").Append(": clip=").Append(a.clip == null ? "null" : a.clip.name)
                  .Append(" playing=").Append(a.isPlaying).Append(" volume=").Append(a.volume.ToString("0.###", CultureInfo.InvariantCulture))
                  .Append(" pitch=").Append(a.pitch.ToString("0.###", CultureInfo.InvariantCulture)).Append(" panLevel=").Append(a.panLevel.ToString("0.###", CultureInfo.InvariantCulture))
                  .Append(" rolloff=").Append(a.rolloffMode).Append(" minDistance=").Append(a.minDistance.ToString("0.###", CultureInfo.InvariantCulture))
                  .Append(" maxDistance=").Append(a.maxDistance.ToString("0.###", CultureInfo.InvariantCulture)).Append(" spread=").Append(a.spread.ToString("0.#", CultureInfo.InvariantCulture))
                  .Append(" doppler=").Append(a.dopplerLevel.ToString("0.###", CultureInfo.InvariantCulture)).Append(" bypassEffects=").Append(a.bypassEffects);
            }
            if (best.GetComponent<AudioListener>() != null) { sb.Append("\nAudioListener (volume ").Append(AudioListener.volume.ToString("0.###", CultureInfo.InvariantCulture)).Append(')'); }
            foreach (MonoBehaviour b in best.GetComponents<MonoBehaviour>())
            {
                if (b == null) { continue; }
                sb.Append('\n').Append(b.GetType().Name).Append(b.enabled ? "" : " (off)").Append(':');
                foreach (System.Reflection.FieldInfo f in b.GetType().GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public))
                {
                    object v = f.GetValue(b);
                    string s;
                    if (v == null) { s = "null"; }
                    else if (v is float) { s = ((float)v).ToString("0.###", CultureInfo.InvariantCulture); }
                    else if (v is Vector3) { s = At((Vector3)v); }
                    else if (v is UnityEngine.Object) { s = ((UnityEngine.Object)v) == null ? "null" : ((UnityEngine.Object)v).name; }
                    else if (v is Array)
                    {
                        // Arrays of objects list their names (at most 8).
                        var arr = (Array)v;
                        var names = new List<string>();
                        foreach (object x in arr)
                        {
                            if (!(x is UnityEngine.Object)) { break; }
                            if (names.Count == 8) { names.Add("..."); break; }
                            names.Add((UnityEngine.Object)x == null ? "null" : ((UnityEngine.Object)x).name);
                        }
                        s = "[" + arr.Length + "]" + (names.Count > 0 ? " " + string.Join(",", names.ToArray()) : "");
                    }
                    else if (v is ValueType || v is string) { s = Convert.ToString(v, CultureInfo.InvariantCulture); }
                    else { continue; }
                    sb.Append(' ').Append(f.Name).Append('=').Append(s);
                }
            }
            return sb.ToString();
        }

        // The nth nearest active object named like the text: exact names before partial ones, not
        // the mods' own objects.
        // Turns the standing player towards the nearest object named like the text (inspect's
        // choice), so that the crosshair is on the middle of its renderer's bounds. A loose object
        // (with a Rigidbody) farther than AimDistance is first put that far in front of the player
        // at its own height, since the game's interaction ray (and so an item's notepad) reaches
        // only a short way. Then the player's
        // yaw (its MouseLook turns the player) and the camera's pitch, which the camera's MouseLook
        // rebuilds every frame from its private rotationY, so that field is set too.
        // The click of Refill petrol and Refill water on what the crosshair is on, or on the object named
        // like the text (aimed at in the same frame, so a moving mouse cannot turn the view away), n times.
        static string Pour(string times, string name)
        {
            int n;
            Camera cam = Camera.main;
            DragRigidbody hands = PlayerHands.Get();
            if (!int.TryParse(times, out n) || n < 1) { return DevHelp.Usage("player pour"); }
            if (cam == null || hands == null || hands.isHolding1 == null) { return "nothing in the hand"; }
            string aimed = name == null ? "" : Aim(name) + "; ";
            Ray ray = new Ray(cam.transform.position, cam.transform.forward);
            RaycastHit hit;
            if (!Physics.Raycast(ray, out hit, hands.maxRayDistance, hands.myLayerMask)) { return aimed + "nothing in the crosshair"; }
            GameObject target = hit.collider.gameObject;
            string before = Content(hands.isHolding1) + " -> " + Content(target);
            int poured = 0;
            while (poured < n && !HandClick.Raycast(ray, out hit, hands.maxRayDistance, hands.myLayerMask)) { poured++; }
            string answer = aimed + "poured " + poured + " of " + n + ": " + before + "; now " + Content(hands.isHolding1) + " -> " + Content(target);
            return poured > 0 ? answer : answer + "; hands busy " + hands.pickingUp + ", held by " + hands.isHolding1.transform.parent + ", paid " + Paid(hands.isHolding1) + " -> " + Paid(target);
        }

        // The held item go is a part of (its mesh, its lid), else go itself.
        static GameObject HeldRoot(DragRigidbody hands, GameObject go)
        {
            foreach (GameObject held in new[] { hands.isHolding1, hands.isHolding2, hands.isHolding3 })
            {
                if (held != null && go.transform.IsChildOf(held.transform)) { return held; }
            }
            return go;
        }

        static string Paid(GameObject item)
        {
            ObjectPickup pickup = item.GetComponent(typeof(ObjectPickup)) as ObjectPickup;
            EngineComponent part = item.GetComponent(typeof(EngineComponent)) as EngineComponent;
            return pickup == null ? "no pickup" : pickup.isPurchased + (part != null && part.totalFuelAmount > 0f && part.fuelLid == null ? " (no fuel lid)" : "");
        }

        static string Content(GameObject item)
        {
            PortableFuel can = item.GetComponent(typeof(PortableFuel)) as PortableFuel;
            WaterBottleLogic bottle = item.GetComponent(typeof(WaterBottleLogic)) as WaterBottleLogic;
            EngineComponent part = item.GetComponent(typeof(EngineComponent)) as EngineComponent;
            string text = can != null ? can.fuelLevel + " l, mix " + can.fuelMix
                : bottle != null ? bottle.waterLevel + "/3" + (bottle.isDirty ? ", dirty" : "")
                : part != null && part.totalFuelAmount > 0f ? part.currentFuelAmount.ToString("0.00") + "/" + part.totalFuelAmount.ToString("0.00") + " l, mix " + part.fuelMix
                : part != null && part.totalWaterCharges > 0 ? part.currentWaterCharges + "/" + part.totalWaterCharges + " units" : "nothing to pour";
            return item.name + " (" + text + ")";
        }

        static string Aim(string text)
        {
            // Not what the hands hold: with a can in the hand "GasCan" means the one on the ground.
            DragRigidbody hands = PlayerHands.Get();
            int n = 1;
            GameObject target = Named(text, n);
            while (target != null && hands != null && PlayerHands.Holds(hands, HeldRoot(hands, target))) { target = Named(text, ++n); }
            if (target == null) { return "no object named like " + text; }
            Camera cam = Camera.main;
            if (cam == null || cam.transform.parent == null) { return "no player camera"; }
            Transform player = cam.transform.parent;
            Renderer r = target.GetComponentInChildren(typeof(Renderer)) as Renderer;
            Vector3 point = r != null ? r.bounds.center : target.transform.position;
            Vector3 dir = point - cam.transform.position;
            Vector3 flat = new Vector3(dir.x, 0f, dir.z);
            if (flat.sqrMagnitude < 1e-6f) { return "the object is straight above or below the camera"; }
            // A loose item comes closer; to a part in the car the player steps up.
            ObjectPickup part = target.GetComponent(typeof(ObjectPickup)) as ObjectPickup;
            if (part != null && part.isInEngine)
            {
                if (flat.magnitude > PartDistance)
                {
                    player.position += flat.normalized * (flat.magnitude - PartDistance);
                    dir = point - cam.transform.position;
                    flat = new Vector3(dir.x, 0f, dir.z);
                }
            }
            else if (flat.magnitude > AimDistance && target.rigidbody != null)
            {
                Vector3 step = flat.normalized * AimDistance - flat;
                Move(target.transform, target.rigidbody, target.transform.position + step);
                point += step;
                dir = point - cam.transform.position;
                flat = new Vector3(dir.x, 0f, dir.z);
            }
            player.rotation = Quaternion.LookRotation(flat, Vector3.up);
            float pitch = Mathf.Atan2(dir.y, flat.magnitude) * Mathf.Rad2Deg;
            MouseLook look = cam.GetComponent(typeof(MouseLook)) as MouseLook;
            if (look != null)
            {
                pitch = Mathf.Clamp(pitch, look.minimumY, look.maximumY);
                System.Reflection.FieldInfo f = typeof(MouseLook).GetField("rotationY", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                if (f != null) { f.SetValue(look, pitch); }
            }
            cam.transform.localEulerAngles = new Vector3(-pitch, 0f, 0f);
            return "looking at " + target.name + " (" + dir.magnitude.ToString("0.0", CultureInfo.InvariantCulture) + " units, pitch " + pitch.ToString("0", CultureInfo.InvariantCulture) + ")";
        }

        const float AimDistance = 1.5f;
        // Within the click's reach (4.25 units), outside the car.
        const float PartDistance = 3f;

        static GameObject Named(string text, int n)
        {
            Vector3 from = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
            var matches = new List<GameObject>();
            foreach (GameObject go in UnityEngine.Object.FindObjectsOfType(typeof(GameObject)))
            {
                if (go.name.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0 && !go.transform.root.name.StartsWith("NorasJalopyMods", StringComparison.Ordinal)) { matches.Add(go); }
            }
            matches.Sort((x, y) =>
            {
                bool ex = string.Equals(x.name, text, StringComparison.OrdinalIgnoreCase), ey = string.Equals(y.name, text, StringComparison.OrdinalIgnoreCase);
                if (ex != ey) { return ex ? -1 : 1; }
                return (x.transform.position - from).sqrMagnitude.CompareTo((y.transform.position - from).sqrMagnitude);
            });
            return matches.Count >= n ? matches[n - 1] : null;
        }

        // Nearest to the camera first, the game's objects before the mods' own (roots named
        // NorasJalopyMods...): the Mini Laika's hundreds of cloned car parts would otherwise fill the list.
        // The objects below the object named like the text that is nearest to the camera (not one
        // of the mods' own), depth levels deep: active state, local position, and for a
        // renderer its mesh, vertex count, submesh count, and materials.
        static string Tree(string text, int depth)
        {
            GameObject root = null;
            float best = float.MaxValue;
            Vector3 from = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
            foreach (GameObject go in UnityEngine.Object.FindObjectsOfType(typeof(GameObject)))
            {
                if (go.name.IndexOf(text, StringComparison.OrdinalIgnoreCase) < 0 || go.transform.root.name.StartsWith("NorasJalopyMods", StringComparison.Ordinal)) { continue; }
                float d = (go.transform.position - from).sqrMagnitude;
                if (d < best) { best = d; root = go; }
            }
            if (root == null) { return "nothing named like " + text; }
            var sb = new StringBuilder();
            TreeLines(sb, root.transform, 0, Math.Max(0, depth));
            return sb.ToString();
        }

        static void TreeLines(StringBuilder sb, Transform t, int level, int depth)
        {
            sb.Append(sb.Length > 0 ? "\n" : "").Append(new string(' ', level * 2)).Append(t.name).Append(t.gameObject.activeSelf ? "" : " (inactive)")
              .Append(" local ").Append(At(t.localPosition));
            Renderer r = t.renderer;
            if (r != null)
            {
                MeshFilter mf = t.GetComponent(typeof(MeshFilter)) as MeshFilter;
                Mesh mesh = mf != null ? mf.sharedMesh : null;
                sb.Append(", renderer ").Append(r.enabled ? "on" : "off");
                if (mesh != null) { sb.Append(", mesh ").Append(mesh.name).Append(" ").Append(mesh.vertexCount).Append(" vertices ").Append(mesh.subMeshCount).Append(" submeshes"); }
                var names = new List<string>();
                foreach (Material m in r.sharedMaterials) { names.Add(m == null ? "-" : m.name); }
                sb.Append(", materials ").Append(string.Join(" ", names.ToArray()));
            }
            // Physics: each collider (type, on or off, trigger) with the object's layer, and a rigidbody.
            foreach (Component c in t.GetComponents(typeof(Collider)))
            {
                Collider col = (Collider)c;
                sb.Append(", ").Append(col.GetType().Name).Append(col.enabled ? " on" : " off").Append(col.isTrigger ? " trigger" : "")
                  .Append(" layer ").Append(LayerMask.LayerToName(t.gameObject.layer));
            }
            Rigidbody body = t.rigidbody;
            if (body != null) { sb.Append(", rigidbody").Append(body.isKinematic ? " kinematic" : "").Append(body.detectCollisions ? "" : " no collisions"); }
            if (level >= depth) { if (t.childCount > 0) { sb.Append(" (+").Append(t.childCount).Append(" children)"); } return; }
            for (int i = 0; i < t.childCount; i++) { TreeLines(sb, t.GetChild(i), level + 1, depth); }
        }

        // Draws only one submesh of the nearest object named like the text (the others get a fully
        // transparent material), or all again ("all"); to see which part of a mesh a submesh is.
        static readonly Dictionary<Renderer, Material[]> submeshOriginal = new Dictionary<Renderer, Material[]>();
        static Material invisible;

        static string Submesh(string text, string which)
        {
            GameObject go = Named(text, 1);
            Renderer r = go == null ? null : go.renderer;
            if (r == null) { return "no renderer named like " + text; }
            Material[] original;
            if (!submeshOriginal.TryGetValue(r, out original)) { original = r.sharedMaterials; submeshOriginal[r] = original; }
            MeshFilter mf = go.GetComponent(typeof(MeshFilter)) as MeshFilter;
            int count = mf != null && mf.sharedMesh != null ? mf.sharedMesh.subMeshCount : original.Length;
            if (which.ToLowerInvariant() == "all") { r.sharedMaterials = original; return go.name + ": all " + count + " submeshes"; }
            int index = (int)Number(which);
            if (invisible == null)
            {
                invisible = new Material(Shader.Find("Transparent/Diffuse"));
                invisible.color = new Color(0f, 0f, 0f, 0f);
            }
            var mats = new Material[count];
            for (int i = 0; i < count; i++) { mats[i] = i == index ? original[Math.Min(i, original.Length - 1)] : invisible; }
            r.sharedMaterials = mats;
            return go.name + ": only submesh " + index + " of " + count;
        }

        // Camera views: instruments, for trying: "hud pos [element]" lists an element's place and
        // tilt; "hud <element> pos <x> <y> <z>" (camera space, world units) and "hud <element> tilt
        // <roll> <pitch> <yaw>" (degrees) set them, "hud <element> size <zoom>" its zoom, "hud <element> parts <dx> <dy>"
        // its needles, hands, or symbols against the faces behind them; "hud scale
        // <s>" the copies' base size; "hud flat <f>" how much of their depth is kept; "hud push <d>" how much nearer the game's parts stand than the own faces; "hud rolls <f>" the odometer rolls' depth; "hud light <f>" their brightness; "hud state" what is shown; "hud rebuild"
        // copies the instruments anew.
        static string Hud(string[] a)
        {
            if (a.Length == 1) { return GfxCameraHud.Positions(null); }
            string first = a[1].ToLowerInvariant();
            if (first == "scale" && a.Length > 2) { GfxCameraHud.Scale = Number(a[2]); return "hud: scale " + a[2]; }
            if (first == "flat" && a.Length > 2) { GfxCameraHud.Flat = Number(a[2]); return "hud: depth kept " + a[2]; }
            if (first == "rolls" && a.Length > 2) { GfxCameraHud.RollsFlat = Number(a[2]); return "hud: odometer rolls keep " + a[2] + " of their depth"; }
            if (first == "push" && a.Length > 2) { GfxCameraHud.Push = Number(a[2]); return "hud: the game's parts " + a[2] + " nearer than the faces"; }
            if (first == "light" && a.Length > 2) { GfxCameraHud.Light = Number(a[2]); GfxCameraHud.ApplyLight(); return "hud: light " + a[2]; }
            if (first == "state") { return GfxCameraHud.State(); }
            if (first == "rebuild") { GfxCameraHud.RebuildRequested = true; return "hud: built anew at the next outside frame"; }
            string element = Array.Find(GfxCameraHud.Names, n => n == first);
            if (element != null && a.Length == 2) { return GfxCameraHud.Positions(element); }
            // One value alone: x, y, z of the place, roll, pitch, yaw of the tilt.
            if (element != null && a.Length == 4)
            {
                string w = a[2].ToLowerInvariant();
                int axis = Array.IndexOf(new[] { "x", "y", "z" }, w);
                int turn = Array.IndexOf(new[] { "roll", "pitch", "yaw" }, w);
                if (axis >= 0 || turn >= 0)
                {
                    GfxCameraHud.Tune tune = GfxCameraHud.Tunes[element];
                    Vector3 one = axis >= 0 ? tune.Pos : tune.Tilt;
                    one[axis >= 0 ? axis : turn] = Number(a[3]);
                    if (axis >= 0) { tune.Pos = one; } else { tune.Tilt = one; }
                    return "hud: " + element + " " + w + " " + a[3];
                }
            }
            if (element != null && a.Length == 5 && a[2].ToLowerInvariant() == "parts")
            {
                GfxCameraHud.Tunes[element].Parts = new Vector2(Number(a[3]), Number(a[4]));
                return "hud: " + element + " parts " + a[3] + " " + a[4];
            }
            if (element != null && a.Length == 4 && a[2].ToLowerInvariant() == "size")
            {
                GfxCameraHud.Tunes[element].Size = Number(a[3]);
                return "hud: " + element + " size " + a[3];
            }
            if (element == null || a.Length < 6) { return DevHelp.Usage("ui hud"); }
            var v = new Vector3(Number(a[3]), Number(a[4]), Number(a[5]));
            switch (a[2].ToLowerInvariant())
            {
                case "pos": GfxCameraHud.Tunes[element].Pos = v; return "hud: " + element + " pos " + a[3] + " " + a[4] + " " + a[5];
                case "tilt": GfxCameraHud.Tunes[element].Tilt = v; return "hud: " + element + " tilt " + a[3] + " " + a[4] + " " + a[5];
            }
            return DevHelp.Usage("ui hud");
        }

        static string Find(string text)
        {
            var sb = new StringBuilder();
            int found = 0;
            var matches = new List<GameObject>();
            var own = new List<GameObject>();
            foreach (GameObject go in UnityEngine.Object.FindObjectsOfType(typeof(GameObject)))
            {
                if (go.name.IndexOf(text, StringComparison.OrdinalIgnoreCase) < 0) { continue; }
                (go.transform.root.name.StartsWith("NorasJalopyMods", StringComparison.Ordinal) ? own : matches).Add(go);
            }
            Vector3 from = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
            Comparison<GameObject> nearest = (x, y) => (x.transform.position - from).sqrMagnitude.CompareTo((y.transform.position - from).sqrMagnitude);
            matches.Sort(nearest);
            own.Sort(nearest);
            matches.AddRange(own);
            foreach (GameObject go in matches)
            {
                if (++found > 12) { continue; }
                string path = go.name;
                for (Transform t = go.transform.parent; t != null; t = t.parent) { path = t.name + "/" + path; }
                Renderer r = go.renderer;
                sb.Append(sb.Length > 0 ? "\n" : "").Append(path).Append(" at ").Append(At(go.transform.position))
                    .Append(", scale ").Append(At(go.transform.lossyScale))
                    .Append(r == null ? "" : ", renderer " + (r.enabled ? "on" : "off") + (r.isVisible ? " visible" : " not visible") + " bounds " + At(r.bounds.center) + " size " + At(r.bounds.size));
            }
            if (found > 12) { sb.Append("\n... ").Append(found - 12).Append(" more"); }
            return found == 0 ? "nothing named like " + text : sb.ToString();
        }

        // Distance from the player, or 0 without a player.
        internal static float PlayerDistance(Vector3 point)
        {
            RigidbodyController player = null;
            Player.Controller(ref player);
            return player == null ? 0f : (point - player.transform.position).magnitude;
        }

        static string Stats()
        {
            AutoStats stats = AutoStats.Instance;
            if (stats == null) { return "no stats overlay"; }
            stats.Level = stats.Level == AutoStatsRules.Hidden ? AutoStatsRules.Full : AutoStatsRules.Hidden;
            return stats.Level == AutoStatsRules.Hidden ? "stats hidden" : "stats shown (top right)";
        }

        static string StatsPrint()
        {
            AutoStats stats = AutoStats.Instance;
            return stats == null ? "no stats overlay" : stats.Snapshot();
        }

        static readonly string[] Towns = { "Berlin", "Dresden", "Sturovo", "Letenye", "Dubrovnik", "Malko Tarnovo", "Istanbul" };

        // A town change without a load: the current town (every Hub_CitySpawn) is removed, the route
        // level set, and the game's own start of that level's town run (RouteGenerator.DresdenStart
        // .. IstanbulStart, as mainMenu.LoadLevelGeneration does after a load): it spawns the town
        // at the world origin with the motel, wakes the player in its bed and parks the car in front
        // (MotelParent.WakeUpInTown). The wake-up runs without its animations (DevConsole), and the
        // player then stands outside the entrance (PlayerOutside): the room he wakes in may be locked.
        static string Town(int level)
        {
            RouteGenerator g = Scene.Route();
            if (g == null) { return "no route generator"; }
            // Berlin has no start of its own: the home is the scene's starting place (destroyed at
            // the first night elsewhere) or the destination a drive home spawns; mainMenu.
            // LoadLevelGeneration knows only the levels 1 to 6.
            if (level == 0) { return "town 0 (Berlin) needs a load: the game spawns the home only as the destination of a drive home"; }
            if (level < 1 || level > 6) { return "town 1..6 (Dresden, Sturovo, Letenye, Dubrovnik, Malko Tarnovo, Istanbul)"; }
            // The wake-up moves the player while the seat holds him as its child: he stays broken
            // (RigidbodyController.FixedUpdate throws every frame) and the game ended soon after.
            RigidbodyController seated = null;
            Player.Controller(ref seated);
            if (seated != null && (seated.driving || Player.IsSat(seated.seatObj))) { return "the player sits in the car; player getout first"; }
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(Hub_CitySpawn))) { UnityEngine.Object.Destroy(((Hub_CitySpawn)o).gameObject); }
            // As the night does (BedLogic): the chosen route goes, so the new town starts without one.
            if (g.routeGenerated) { g.DeleteRoute(); }
            g.spawnedHub = null;
            g.routeLevel = level;
            g.drivingTowardsHome = false;
            switch (level)
            {
                case 1: g.DresdenStart(); break;
                case 2: g.SturovoStart(); break;
                case 3: g.LetenyeStart(); break;
                case 4: g.StartCoroutine("DubrovnikStart"); break;
                case 5: g.MalkoTarnovoStart(); break;
                case 6: g.IstanbulStart(); break;
            }
            if (DevConsole.Instance != null) { DevConsole.Instance.RestartWake(); DevConsole.Instance.OutsideAfterWake = true; }
            return "town " + Towns[level] + " (route level " + level + ")";
        }

        // Outside the motel after a town change: in front of its entrance door, facing it. The
        // entrance is the motel's door without a room key (EnvironmentDoors.keyName) nearest to the
        // reception (MotelLogic.lobbyNode). The player stands 4 units from the middle of the door
        // leaf (the EnvironmentDoors object is its handle, at the edge) along the leaf's normal, on
        // the side away from the reception. Without that door: behind the car, which the wake-up
        // parks nose to the building, facing the building (the bed inside stands for it).
        internal static string PlayerOutside(MotelLogic motel, Vector3 building)
        {
            RigidbodyController player = null;
            Player.Controller(ref player);
            EnvironmentDoors entrance = null;
            if (player != null && motel != null && motel.lobbyNode != null)
            {
                Vector3 lobby = motel.lobbyNode.position;
                foreach (EnvironmentDoors d in motel.transform.root.GetComponentsInChildren<EnvironmentDoors>())
                {
                    if (!string.IsNullOrEmpty(d.keyName)) { continue; }
                    if (entrance == null || (d.transform.position - lobby).sqrMagnitude < (entrance.transform.position - lobby).sqrMagnitude) { entrance = d; }
                }
                if (entrance != null)
                {
                    Vector3 outward;
                    Vector3 door = DoorMiddle(entrance, out outward);
                    if (Vector3.Dot(outward, door - lobby) < 0f) { outward = -outward; }
                    outward.y = 0f;
                    if (outward.sqrMagnitude > 0.01f)
                    {
                        string doorGround;
                        Vector3 spot = OnGround(door + outward.normalized * 4f, player.transform, 1f, null, out doorGround);
                        if (doorGround != "none")
                        {
                            Move(player.transform, player.rigidbody, spot);
                            player.transform.rotation = Quaternion.LookRotation(-outward.normalized, Vector3.up);
                            return "player at the motel's entrance door at " + At(spot) + ", ground " + doorGround;
                        }
                    }
                }
            }
            CarLogic car = Scene.LogicOf(Scene.CarObject());
            Rigidbody carBody = car == null ? null : Scene.Body(car.transform);
            if (player == null || carBody == null) { return "no player or car; the player stays in the room"; }
            Bounds b = CarBounds(carBody);
            Vector3 away = b.center - building;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) { away = Vector3.forward; }
            string ground;
            Vector3 target = OnGround(b.center + away.normalized * (CarSize(carBody) + 1.5f), player.transform, 1f, carBody.transform, out ground);
            if (ground == "none") { return "no ground behind the car; the player stays in the room"; }
            Move(player.transform, player.rigidbody, target);
            Vector3 look = building - target;
            look.y = 0f;
            if (look.sqrMagnitude > 0.01f) { player.transform.rotation = Quaternion.LookRotation(look, Vector3.up); }
            return "player outside the motel at " + At(target) + ", behind the car, ground " + ground;
        }

        // The middle of a door leaf and its normal: the nearest renderer above the handle whose name
        // has "Door" in it (DoorPlain_02 in the motel), its bounds' centre at the handle's height and
        // the thinnest axis of its mesh; else the handle with its forward axis.
        static Vector3 DoorMiddle(EnvironmentDoors handle, out Vector3 normal)
        {
            for (Transform t = handle.transform.parent; t != null && t != handle.transform.root; t = t.parent)
            {
                MeshFilter mesh = t.GetComponent(typeof(MeshFilter)) as MeshFilter;
                if (t.renderer == null || mesh == null || mesh.sharedMesh == null || t.name.IndexOf("Door", StringComparison.OrdinalIgnoreCase) < 0) { continue; }
                Vector3 size = mesh.sharedMesh.bounds.size;
                Vector3 local = size.x <= size.y && size.x <= size.z ? Vector3.right : size.y <= size.z ? Vector3.up : Vector3.forward;
                normal = t.TransformDirection(local);
                normal.y = 0f;
                Vector3 c = t.renderer.bounds.center;
                c.y = handle.transform.position.y;
                return c;
            }
            normal = handle.transform.forward;
            normal.y = 0f;
            return handle.transform.position;
        }

        // The player wakes in bed with the camera off the body (mainMenu.isAsleep); the game's own
        // getting up (mainMenu.EnabledLookAndWalk) puts it back and enables look and walk.
        static string GetUp()
        {
            mainMenu menu = Camera.main == null ? null : Camera.main.GetComponent(typeof(mainMenu)) as mainMenu;
            if (menu == null) { return "no player camera"; }
            if (!menu.isAsleep) { return "the player is awake"; }
            menu.StartCoroutine("EnabledLookAndWalk");
            return "getting up";
        }

        static string Route(int number)
        {
            RouteGenerator g = Scene.Route();
            if (g == null) { return "no route generator"; }
            if (g.routeGenerated) { return "a route is chosen already (" + g.routeChosen + ")"; }
            return QolAutoRoute.ChooseRoute(g, "dev", number) ? "route " + g.routeChosen + " chosen, " + g.routeChosenLength + " segments" : "no route available";
        }

        // The spawned road segments, in the order they were spawned (Unity gives later objects
        // lower instance ids).
        static System.Collections.Generic.List<SpawnContinue> SegmentList()
        {
            var list = new System.Collections.Generic.List<SpawnContinue>();
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(SpawnContinue))) { list.Add((SpawnContinue)o); }
            list.Sort((x, y) => y.GetInstanceID().CompareTo(x.GetInstanceID()));
            return list;
        }

        static string Segments()
        {
            var list = SegmentList();
            var sb = new StringBuilder(list.Count + " segments");
            for (int i = 0; i < list.Count; i++) { sb.Append("\n").Append(i + 1).Append(' ').Append(list[i].name).Append(' ').Append(At(list[i].transform.position)); }
            return sb.ToString();
        }

        static GameObject TownGate()
        {
            RouteGenerator g = Scene.Route();
            GameObject town = g == null ? null : g.spawnedHub != null ? g.spawnedHub : g.startingEnvironment;
            Hub_CitySpawn hub = town == null ? null : town.GetComponent(typeof(Hub_CitySpawn)) as Hub_CitySpawn;
            return hub == null ? null : hub.gateObj;
        }

        // As Time of day fixed sets the clock; the light follows with the game's own transitions.
        static string SetTime(float hour)
        {
            DNC_DayNight cycle = UnityEngine.Object.FindObjectOfType(typeof(DNC_DayNight)) as DNC_DayNight;
            if (cycle == null) { return "no day cycle"; }
            cycle._timeInSeconds = hour * 3600f;
            cycle.timeInHours = hour;
            return "time " + hour.ToString("0.00", CultureInfo.InvariantCulture) + " h";
        }

        // Whole units into the wallet; the cents (two decimals) only count with Money with cents on.
        // A negative amount is a debt: the whole part rounded down plus the cents (-6.50 is -7 with
        // 50 cents). The wallet note is redrawn as after a payment (Wallet.ChangeMoneyPart2 with
        // nothing incoming).
        static string Money(float amount)
        {
            Wallet wallet = UnityEngine.Object.FindObjectOfType(typeof(Wallet)) as Wallet;
            if (wallet == null) { return "no wallet"; }
            int whole = Mathf.FloorToInt(amount);
            wallet.totalWealth = whole;
            EcoMoneyCents.Cents = Mathf.RoundToInt((amount - whole) * 100f);
            wallet.incomingFunds = 0;
            wallet.ChangeMoneyPart2();
            return "money " + Amount(whole) + (EcoMoneyCents.Cents > 0 ? " (with cents)" : "") + ", wallet note \"" + (wallet.moneyText == null ? "-" : ((TextMesh)wallet.moneyText.GetComponent(typeof(TextMesh))).text) + "\"";
        }

        static string MoneyState()
        {
            Wallet wallet = UnityEngine.Object.FindObjectOfType(typeof(Wallet)) as Wallet;
            return wallet == null ? "no wallet" : WalletText(wallet);
        }

        // The wallet as the checks see it (totalWealth, with the cents of Money with cents) and what is
        // still to be added (incomingFunds).
        static string WalletText(Wallet wallet)
        {
            return "wallet " + Amount(wallet.totalWealth) + ", incoming " + wallet.incomingFunds;
        }

        // The whole part with the cents of Money with cents as one amount ("-6.50"), the whole part alone without cents.
        // The wallet note shows a debt without a sign (red only), so the console adds the sign itself.
        static string Amount(int whole)
        {
            if (EcoMoneyCents.Cents <= 0) { return whole.ToString(CultureInfo.InvariantCulture); }
            bool debt = whole * 100L + EcoMoneyCents.Cents < 0;
            return (debt ? "-" : "") + EcoMoneyCentsRules.Text(whole, EcoMoneyCents.Cents);
        }

        // A payment as the shop's checkout does it: the affordability check on the wallet, the price into
        // incomingFunds (through the cents of Money with cents), and Wallet.UpdateWealth.
        static string Pay(float price)
        {
            Wallet wallet = UnityEngine.Object.FindObjectOfType(typeof(Wallet)) as Wallet;
            if (wallet == null) { return "no wallet"; }
            string text = price.ToString("0.##", CultureInfo.InvariantCulture);
            if (!(EcoMoneyCents.Funds(wallet.totalWealth) >= price)) { return "refused " + text + ": " + WalletText(wallet); }
            wallet.incomingFunds = (int)EcoMoneyCents.Charge((float)wallet.incomingFunds, price);
            wallet.UpdateWealth();
            return "paid " + text + ": " + WalletText(wallet);
        }

        // A click on the driver's seat (CarLogic.playerSeat), as the player does it, then a click on
        // the driver's door once seated when it stands open, as the player closes it from inside:
        // an open door swings while driving and can hit the border booth.
        static string Sit()
        {
            CarLogic car = Scene.LogicOf(Scene.CarObject());
            if (car == null || car.playerSeat == null) { return "no driver's seat"; }
            car.playerSeat.SendMessage("Trigger", SendMessageOptions.DontRequireReceiver);
            DoorLogic door = car.leftDoor == null ? null : car.leftDoor.GetComponentInChildren<DoorLogic>();
            if (door == null || !door.open || DevConsole.Instance == null) { return "sitting down"; }
            DevConsole.Instance.StartCoroutine(CloseDoorWhenSeated(door));
            return "sitting down, then closing the driver's door";
        }

        static System.Collections.IEnumerator CloseDoorWhenSeated(DoorLogic door)
        {
            float until = Time.realtimeSinceStartup + 5f;
            RigidbodyController player = null;
            while (Time.realtimeSinceStartup < until)
            {
                Player.Controller(ref player);
                if (player != null && Player.IsSat(player.seatObj)) { break; }
                yield return null;
            }
            // The sit-down move ends after the seat flag; a click during it would be lost.
            yield return new WaitForSeconds(0.5f);
            if (!door.open) { DevConsole.Instance.Report("sit: the driver's door is closed"); yield break; }
            door.gameObject.SendMessage("Trigger", SendMessageOptions.DontRequireReceiver);
            float closed = Time.realtimeSinceStartup + 2f;
            while (door.open && Time.realtimeSinceStartup < closed) { yield return null; }
            DevConsole.Instance.Report("sit: driver's door " + (door.open ? "still open" : "closed"));
        }

        // The ground ahead of the car along its heading: the height of the highest solid surface
        // below a point 30 units up, every step units up to distance; for finding hills.
        static string Ahead(float distance, float step)
        {
            CarLogic car = Scene.LogicOf(Scene.CarObject());
            Rigidbody body = car == null ? null : Scene.Body(car.transform);
            if (body == null) { return "no car"; }
            if (step < 1f) { step = 1f; }
            Vector3 forward = body.transform.forward;
            forward.y = 0f;
            forward.Normalize();
            var sb = new StringBuilder("ground ahead (distance: height):");
            for (float d = 0f; d <= distance; d += step)
            {
                Vector3 p = body.position + forward * d;
                float best = float.MinValue;
                foreach (RaycastHit hit in Physics.RaycastAll(p + Vector3.up * 30f, Vector3.down, 80f))
                {
                    if (hit.collider == null || hit.collider.isTrigger || hit.transform.IsChildOf(body.transform)) { continue; }
                    if (hit.point.y > best) { best = hit.point.y; }
                }
                sb.Append(' ').Append(d.ToString("0", CultureInfo.InvariantCulture)).Append(':').Append(best == float.MinValue ? "-" : best.ToString("0.0", CultureInfo.InvariantCulture));
            }
            return sb.ToString();
        }

        // The inventory part of the night's save (mainMenu.SaveInventory): it writes boot, roof and
        // home storage to the save and runs the karma roll on the unpaid goods in boot and roof
        // (SavingStolenGoods, which No karma replaces), without a night and a day change. It writes
        // the save. SaveInventory appends to the save lists, which still hold the loaded inventory;
        // mainMenu.SaveData empties them first (boot and roof lists per slot size, the trade goods
        // and basket lists), and so does this, or every item would be saved twice.
        static string SaveInventory()
        {
            mainMenu menu = Camera.main == null ? null : Camera.main.GetComponent(typeof(mainMenu)) as mainMenu;
            if (menu == null) { return "no player camera"; }
            int cleared = 0;
            foreach (System.Reflection.FieldInfo f in typeof(mainMenu).GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic))
            {
                string n = f.Name;
                bool saveList = n.StartsWith("bootInventory", StringComparison.Ordinal) || n.StartsWith("roofInventory", StringComparison.Ordinal)
                    || n == "basketInventorySaveList" || n == "currentBasketsInInventory";
                System.Collections.IList list = saveList ? f.GetValue(menu) as System.Collections.IList : null;
                if (list == null) { continue; }
                list.Clear();
                cleared++;
            }
            menu.SaveInventory();
            return "inventory saved (karma roll included; " + cleared + " save lists emptied first, as SaveData does)";
        }

        // The lists of mainMenu (the save's inventory and item lists): name, count, and the first
        // values; only lists whose name contains the filter, without one only those with entries.
        static string SaveLists(string filter)
        {
            mainMenu menu = Camera.main == null ? null : Camera.main.GetComponent(typeof(mainMenu)) as mainMenu;
            if (menu == null) { return "no player camera"; }
            var sb = new StringBuilder();
            int shown = 0;
            foreach (System.Reflection.FieldInfo f in typeof(mainMenu).GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic))
            {
                if (filter.Length > 0 && f.Name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0) { continue; }
                System.Collections.IList list = f.GetValue(menu) as System.Collections.IList;
                if (list == null || f.FieldType.IsArray || (filter.Length == 0 && list.Count == 0)) { continue; }
                sb.Append(shown++ == 0 ? "" : "\n").Append(f.Name).Append(": ").Append(list.Count);
                for (int i = 0; i < list.Count && i < 8; i++)
                {
                    object v = list[i];
                    sb.Append(i == 0 ? " [" : ", ").Append(v is float ? ((float)v).ToString("0.##", CultureInfo.InvariantCulture) : v is UnityEngine.Object ? ((UnityEngine.Object)v).name : Convert.ToString(v, CultureInfo.InvariantCulture));
                }
                if (list.Count > 0) { sb.Append(list.Count > 8 ? ", ...]" : "]"); }
            }
            return shown == 0 ? "no lists" + (filter.Length > 0 ? " named like " + filter : " with entries") : sb.ToString();
        }

        // Direct access to the save's keys (ES2, the game's default save file): "es2 <key>" whether it
        // exists and its value read as int, float, bool, and string (what does not fit says so);
        // "es2 int|float|bool|string <key> <value>" writes it; "es2 delete <key>". Writes change the
        // save: only with a backup of it.
        static string Es2(string[] a)
        {
            if (a.Length == 2)
            {
                string key = a[1];
                if (!ES2.Exists(key)) { return key + ": not in the save"; }
                var sb = new StringBuilder(key + ":");
                sb.Append(" int ").Append(Try(() => Convert.ToString(ES2.Load<int>(key), CultureInfo.InvariantCulture)));
                sb.Append(", float ").Append(Try(() => ES2.Load<float>(key).ToString("0.###", CultureInfo.InvariantCulture)));
                sb.Append(", bool ").Append(Try(() => ES2.Load<bool>(key).ToString()));
                sb.Append(", string ").Append(Try(() => ES2.Load<string>(key)));
                return sb.ToString();
            }
            if (a.Length == 3 && a[1].ToLowerInvariant() == "delete")
            {
                if (!ES2.Exists(a[2])) { return a[2] + ": not in the save"; }
                ES2.Delete(a[2]);
                return a[2] + ": deleted";
            }
            if (a.Length != 4) { return DevHelp.Usage("save key"); }
            string type = a[1].ToLowerInvariant(), k = a[2], v = a[3];
            switch (type)
            {
                case "int": ES2.Save((int)Number(v), k); break;
                case "float": ES2.Save(Number(v), k); break;
                case "bool": ES2.Save(v == "1" || v.ToLowerInvariant() == "true", k); break;
                case "string": ES2.Save(v, k); break;
                default: return DevHelp.Usage("save key");
            }
            return k + ": saved as " + type + " " + v;
        }

        static string Try(Func<string> read)
        {
            try { return read(); }
            catch (Exception e) { return "(" + e.GetType().Name + ")"; }
        }

        // The inventory sizes of the loaded items (ObjectPickup.dimensionX/Y/Z: the slot type they take
        // in boot, roof rack, and home storage), scene objects and prefabs; with a size only those.
        static string Sizes(string[] a)
        {
            string only = a.Length >= 4 ? a[1] + "x" + a[2] + "x" + a[3] : null;
            var count = new Dictionary<string, int>();
            var names = new Dictionary<string, List<string>>();
            foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(typeof(ObjectPickup)))
            {
                var p = o as ObjectPickup;
                if (p == null) { continue; }
                string size = p.dimensionX + "x" + p.dimensionY + "x" + p.dimensionZ;
                if (only != null && size != only) { continue; }
                if (!count.ContainsKey(size)) { count[size] = 0; names[size] = new List<string>(); }
                count[size]++;
                string n = p.gameObject.name.Replace("(Clone)", "");
                if (!names[size].Contains(n)) { names[size].Add(n); }
            }
            if (count.Count == 0) { return "no items" + (only != null ? " of size " + only : ""); }
            var sb = new StringBuilder();
            foreach (KeyValuePair<string, int> kv in count)
            {
                List<string> n = names[kv.Key];
                sb.Append(sb.Length == 0 ? "" : "\n").Append(kv.Key).Append(": ").Append(kv.Value).Append(" (")
                  .Append(string.Join(", ", n.GetRange(0, Math.Min(n.Count, only != null ? 60 : 8)).ToArray())).Append(n.Count > (only != null ? 60 : 8) ? ", ..." : "").Append(")");
            }
            return sb.ToString();
        }

        // The motel guests behind the room doors (doorKnocking.personalityType, rolled by
        // MotelLogic.SetGuests; the doorKnocking sits up to two levels above roomDoors[i]): 1 shady
        // (money under the door at the first knock), 2 angry, 0 silent. The player's room is marked.
        static string Guests()
        {
            var sb = new StringBuilder();
            int shady = 0, angry = 0, silent = 0;
            string[] rooms = { "1A", "1B", "2A", "2B", "2C" };
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(MotelLogic)))
            {
                MotelLogic motel = (MotelLogic)o;
                if (motel.roomDoors == null) { continue; }
                for (int i = 0; i < motel.roomDoors.Length; i++)
                {
                    doorKnocking d = null;
                    for (Transform t = motel.roomDoors[i] == null ? null : motel.roomDoors[i].transform; t != null && d == null; t = t.parent) { d = t.GetComponent(typeof(doorKnocking)) as doorKnocking; }
                    if (d == null) { continue; }
                    bool own = i == motel.roomNumber;
                    string type = d.personalityType == 1 ? "shady" : d.personalityType == 2 ? "angry" : "silent";
                    if (!own) { if (d.personalityType == 1) { shady++; } else if (d.personalityType == 2) { angry++; } else { silent++; } }
                    sb.Append('\n').Append(i < rooms.Length ? rooms[i] : i.ToString(CultureInfo.InvariantCulture)).Append(' ').Append(type).Append(own ? " (the player's room)" : "");
                }
            }
            return shady + " shady, " + angry + " angry, " + silent + " silent behind the other rooms" + sb;
        }

        // The travel book as the player uses it: "book open" is the click on the book
        // (MapLogic.PickUp; it opens with a tween and sets isBookOpen at its end), "book route <n>"
        // the click on route n of the open page (MapRelay.LockMap, which the click runs when the
        // route text is highlighted), "book turn right|left" the click on a page corner
        // (mapPageTurner.Trigger), "book" whether it is open and which spread it shows.
        // "book anim [<state> [t]]" and "book speed <f>" drive the book's Animator directly (its
        // states below), for looking at the page turns frame by frame.
        static string Book(string[] a)
        {
            MapLogic map = UnityEngine.Object.FindObjectOfType(typeof(MapLogic)) as MapLogic;
            if (map == null) { return "no travel book"; }
            string what = a.Length > 1 ? a[1].ToLowerInvariant() : "";
            if (what == "") { return "travel book " + (map.isBookOpen ? "open" : "closed") + ", spread " + map.pageNumber + (map.isTurningPage ? ", turning" : "") + ", " + BookState(map); }
            if (what == "turn" && a.Length > 2)
            {
                bool right = a[2].ToLowerInvariant() == "right";
                if (!right && a[2].ToLowerInvariant() != "left") { return DevHelp.Usage("car book"); }
                foreach (mapPageTurner t in map.GetComponentsInChildren<mapPageTurner>(true))
                {
                    if (t.rightPage != right) { continue; }
                    if (!t.gameObject.activeInHierarchy) { return "the " + a[2] + " page corner is not shown (spread " + map.pageNumber + ")"; }
                    t.Trigger();
                    return "page corner " + a[2] + " clicked (spread " + map.pageNumber + " after the click)";
                }
                return "no " + a[2] + " page corner";
            }
            if (what == "anim" || what == "speed")
            {
                Animator anim = map.animatedBook == null ? null : map.animatedBook.GetComponent(typeof(Animator)) as Animator;
                if (anim == null) { return "the travel book has no animator"; }
                if (what == "speed")
                {
                    if (a.Length > 2) { anim.speed = Number(a[2]); }
                    return "book animator speed " + anim.speed.ToString("0.###", CultureInfo.InvariantCulture);
                }
                if (a.Length == 2) { return BookState(map); }
                string state = a[2];
                if (Array.IndexOf(BookStates, state) < 0) { return "no state " + state + "; states: " + string.Join(", ", BookStates); }
                float t = a.Length > 3 ? Number(a[3]) : 0f;
                anim.Play(state, 0, t);
                return "book animator playing " + state + " from " + t.ToString("0.###", CultureInfo.InvariantCulture);
            }
            if (what == "open")
            {
                if (map.isBookOpen) { return "the travel book is open already"; }
                map.PickUp();
                return "opening the travel book";
            }
            if (what == "select" && a.Length > 2)
            {
                if (!map.isBookOpen) { return "the travel book is closed; car book open first"; }
                RouteGenerator g = Scene.Route();
                int n = (int)Number(a[2]);
                GameObject text = g == null ? null : n == 1 ? g.mapText1 : n == 2 ? g.mapText2 : n == 3 ? g.mapText3 : null;
                MapRelay relay = text == null ? null : text.GetComponent(typeof(MapRelay)) as MapRelay;
                if (relay == null) { return "no route " + n + " in the book"; }
                if (!text.activeInHierarchy) { return "route " + n + " is not on the open page"; }
                if (relay.mapIsLocked) { return "route " + n + " is locked"; }
                relay.LockMap();
                return "route " + n + " clicked in the book (" + relay.distance + ")";
            }
            return DevHelp.Usage("car book");
        }

        // The states of the travel book's Animator (controller "Map" on Map_Diary_New). Page1Turn and
        // Page2Turn turn the two leaves the game uses (to the stats and to the stamps), each with its
        // TurnBack; Page3Turn and Page3FoldGo turn a third leaf, but no transition leads to them
        // and Page3Turn falls back to Page2Static.
        static readonly string[] BookStates =
        {
            "BookClosed", "BookOpen", "BookOpenStatic", "Page1FoldGo", "Page1Turn", "Page1TurnBack", "Page1Static",
            "Page2FoldGo", "Page2FoldBack", "Page2FoldBack 0", "Page2Turn", "Page2TurnBack", "Page2Static", "Page3FoldGo", "Page3Turn",
        };

        static string BookState(MapLogic map)
        {
            Animator anim = map.animatedBook == null ? null : map.animatedBook.GetComponent(typeof(Animator)) as Animator;
            if (anim == null) { return "no animator"; }
            AnimatorStateInfo info = anim.GetCurrentAnimatorStateInfo(0);
            string name = "?";
            foreach (string s in BookStates) { if (info.IsName(s)) { name = s; break; } }
            return "animator " + name + " at " + info.normalizedTime.ToString("0.00", CultureInfo.InvariantCulture) + " of " + info.length.ToString("0.00", CultureInfo.InvariantCulture)
                + " s" + (anim.IsInTransition(0) ? ", in a transition" : "") + ", speed " + anim.speed.ToString("0.###", CultureInfo.InvariantCulture);
        }

        // Where the travel book and the Laika manual are: open or closed, the parent, the offset from
        // the place the game puts each back to at the end of its closing tween (MapLogic.doorLoc, the
        // door pocket; MagazineLogic.dropOffPoint, Frame/LaikaDropOff), and item and place in the
        // axes of the car's rigidbody (FrameHolder). An item left behind its place shows as an offset
        // from it; a place that moves in the car shows in its car position.
        // Cockpit settings are saved: the windows and flaps now and in the save; "toggle" clicks each once
        // through the game's own methods (WindowLogic.Trigger, the MirrorLogic.Trigger coroutine).
        static string Cockpit(string act)
        {
            CarLogic car = Scene.LogicOf(Scene.CarObject());
            if (car == null) { return "no car"; }
            if (act == "toggle")
            {
                var sb = new StringBuilder("clicked:");
                foreach (bool passenger in new[] { false, true })
                {
                    WindowLogic w = QolKeepCockpit.Window(car, passenger);
                    if (w == null) { continue; }
                    w.Trigger();
                    sb.Append(passenger ? " passenger window" : " driver window").Append(" (openChance ").Append(w.openChance).Append(')');
                }
                foreach (MirrorLogic m in QolKeepCockpit.Flaps(car))
                {
                    m.StartCoroutine(m.Trigger());
                    sb.Append("; ").Append(m.transform.parent.name);
                }
                return sb.ToString();
            }
            if (act != "") { return DevHelp.Usage("car cockpit"); }
            var states = QolKeepCockpit.Current();
            var now = new StringBuilder("now: ");
            foreach (var s in states) { now.Append(s.Key).Append('=').Append(s.Value ? 1 : 0).Append("; "); }
            string saved = QolKeepCockpit.SavedValue();
            return now.ToString().TrimEnd(' ', ';') + "\nsaved: " + (saved ?? "(none)");
        }

        static string Books()
        {
            GameObject carObject = Scene.CarObject();
            Rigidbody body = carObject == null ? null : Scene.Body(carObject.transform);
            var sb = new StringBuilder();
            MapLogic map = UnityEngine.Object.FindObjectOfType(typeof(MapLogic)) as MapLogic;
            if (map == null) { sb.Append("travel book: none"); }
            else { BookLine(sb, "travel book", map.transform, map.doorLoc, map.isBookOpen, body); }
            sb.Append('\n');
            MagazineLogic manual = HelperPickUpKeys.Manual();
            if (manual == null) { sb.Append("manual: none (not handed over yet, or not loaded)"); }
            else { BookLine(sb, "manual", manual.transform, manual.dropOffPoint, manual.isBookOpen, body); }
            return sb.ToString();
        }

        static void BookLine(StringBuilder sb, string label, Transform item, Transform place, bool open, Rigidbody body)
        {
            sb.Append(label).Append(open ? ": open" : ": closed").Append(", parent ").Append(item.parent == null ? "-" : FullPath(item.parent));
            if (place == null) { sb.Append(", no place"); }
            else
            {
                sb.Append(", from its place ").Append(place.InverseTransformPoint(item.position).ToString("F2"))
                  .Append(" (").Append(Vector3.Distance(place.position, item.position).ToString("0.00", CultureInfo.InvariantCulture))
                  .Append(" units, ").Append(Quaternion.Angle(place.rotation, item.rotation).ToString("0", CultureInfo.InvariantCulture)).Append(" deg)");
            }
            if (body == null) { sb.Append(", no car"); return; }
            sb.Append(", in the car ").Append(body.transform.InverseTransformPoint(item.position).ToString("F2"));
            if (place != null) { sb.Append(", place in the car ").Append(body.transform.InverseTransformPoint(place.position).ToString("F2")); }
        }

        static string FullPath(Transform t)
        {
            string path = t.name;
            for (Transform p = t.parent; p != null; p = p.parent) { path = p.name + "/" + path; }
            return path;
        }

        // The first segment of the leg that is a piece of the dirt road with ruts (prefab name with
        // "_0-0_", road width class 0), or 0.
        static int DirtSegment()
        {
            var list = SegmentList();
            for (int i = 0; i < list.Count; i++) { if (list[i].name.IndexOf("_0-0_", StringComparison.Ordinal) >= 0) { return i + 1; } }
            return 0;
        }

        // Out of the car as the player does it: the car's exit (the driver's door's doorExit, a
        // DoorExitLogic) is active only while the driver's door is open, so the door is opened
        // first (the click on it, DoorLogic.Trigger) when needed; once the exit is active its
        // Trigger runs (off the seat, tweened to the door's exit point). The door's click activates
        // the exit only when it opens the door with the player sat and the car not in driving mode
        // (at once, or DoorExitCheck 0.5 s later); a click on a door that is already open closes
        // it, so an open door without an active exit is closed and opened again. During a border
        // check the game locks the driver's door (CarLogic.BorderControlState) until the barrier
        // opens or the fine is asked for; then nothing is clicked.
        static string GetOut()
        {
            RigidbodyController player = null;
            Player.Controller(ref player);
            if (player == null || !Player.IsSat(player.seatObj)) { return "the player does not sit in the car"; }
            if (player.driving) { return "the player drives; car drive off first"; }
            CarLogic car = Scene.LogicOf(Scene.CarObject());
            if (car == null) { return "no car"; }
            DoorLogic door = car.leftDoor == null ? null : car.leftDoor.GetComponentInChildren<DoorLogic>();
            DoorExitLogic exit = door != null && door.doorExit != null ? door.doorExit.GetComponent(typeof(DoorExitLogic)) as DoorExitLogic : null;
            if (exit == null)
            {
                foreach (DoorExitLogic e in car.transform.root.GetComponentsInChildren<DoorExitLogic>(true))
                {
                    if (exit == null || e.seatObj == player.seatObj) { exit = e; }
                }
            }
            if (exit == null) { return "no door exit in the car"; }
            if (exit.gameObject.activeInHierarchy)
            {
                exit.Trigger();
                return "getting out at " + exit.name;
            }
            if (door == null) { return "no driver's door"; }
            if (door.isLocked) { return "the driver's door is locked (border check; it opens with the barrier or the fine)"; }
            if (DevConsole.Instance == null) { return "no console object"; }
            DevConsole.Instance.StartCoroutine(GetOutThroughDoor(car, door, exit));
            return door.open ? "closing and opening the driver's door, then getting out" : "opening the driver's door, then getting out";
        }

        static System.Collections.IEnumerator GetOutThroughDoor(CarLogic car, DoorLogic door, DoorExitLogic exit)
        {
            if (door.open)
            {
                door.gameObject.SendMessage("Trigger", SendMessageOptions.DontRequireReceiver);
                float closed = Time.realtimeSinceStartup + 2f;
                while (door.open && Time.realtimeSinceStartup < closed) { yield return null; }
                // The close tween runs 0.3 s; the next click before its end would start the open
                // tween against it.
                yield return new WaitForSeconds(0.5f);
            }
            door.gameObject.SendMessage("Trigger", SendMessageOptions.DontRequireReceiver);
            float until = Time.realtimeSinceStartup + 3f;
            while (!exit.gameObject.activeInHierarchy && Time.realtimeSinceStartup < until) { yield return null; }
            if (!exit.gameObject.activeInHierarchy)
            {
                SeatLogic seat = door.carSeat == null ? null : door.carSeat.GetComponent(typeof(SeatLogic)) as SeatLogic;
                DevConsole.Instance.Report("getout: the exit did not become active (door " + (door.open ? "open" : "closed") + (door.isLocked ? ", locked" : "")
                    + (door.isBroken ? ", broken" : "") + ", car driving " + car.isDriving + ", seat sat " + (seat != null && seat.isSat) + ")");
                yield break;
            }
            // Start (which finds the camera) runs before the first Update of the activated exit.
            yield return null;
            exit.Trigger();
            DevConsole.Instance.Report("getout: out at " + exit.name);
        }

        // "car drive off": out of driving mode as the player leaves it, with a click on the steering
        // wheel while driving (WheelLogic.Trigger with the handbrake lever at 1 calls DrivingStop and
        // the uncle's HandBrakeCarStopped).
        static string DriveOff()
        {
            CarLogic car = Scene.LogicOf(Scene.CarObject());
            WheelLogic wheel = SteeringWheel.Of(car);
            if (wheel == null || car == null) { return "no steering wheel"; }
            RigidbodyController player = null;
            Player.Controller(ref player);
            if (player == null || !player.driving) { return "not in driving mode"; }
            if (car.preventHandBrake) { return "handbrake blocked"; }
            SteeringWheel.Click(wheel);
            return "driving mode off";
        }

        // A click on the steering wheel (driving mode), refused for the same reasons as the game's.
        static string Drive()
        {
            CarLogic car = Scene.LogicOf(Scene.CarObject());
            WheelLogic wheel = SteeringWheel.Of(car);
            string blocked = SteeringWheel.Blocked(wheel, car);
            if (blocked != null) { return "no driving mode: " + blocked; }
            SteeringWheel.Click(wheel);
            return "driving mode";
        }

        // The car and its wheels carry rigidbodies of their own; moving only the main one let the
        // others pull it and threw the car around. So every rigidbody of the car is held
        // kinematic, moved together with the car, and released with no speed after a few physics
        // steps, once the new place's colliders have been met.
        const int SettleSteps = 5;

        static System.Collections.IEnumerator SettleCar(Rigidbody body, Vector3 target, Quaternion upright, Action then)
        {
            Rigidbody[] all = body.GetComponentsInChildren<Rigidbody>(true);
            var wasKinematic = new bool[all.Length];
            for (int i = 0; i < all.Length; i++) { wasKinematic[i] = all[i].isKinematic; if (!wasKinematic[i]) { all[i].velocity = Vector3.zero; all[i].angularVelocity = Vector3.zero; } all[i].isKinematic = true; }
            body.transform.rotation = upright;
            body.transform.position = target;
            for (int step = 0; step < SettleSteps; step++) { yield return new WaitForFixedUpdate(); }
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] == null) { continue; }
                all[i].isKinematic = wasKinematic[i];
                if (!all[i].isKinematic) { all[i].velocity = Vector3.zero; all[i].angularVelocity = Vector3.zero; }
            }
            if (then != null) { then(); }
        }

        // The free space beside the car towards side: rays from the car's side (front, middle, rear;
        // at wheel and at window height) outwards; the shortest distance to a solid collider that
        // is not part of the car or the player, in game units (a tyre is about 0.9 wide).
        static string SideGap(Rigidbody body, Vector3 side, Vector3 along)
        {
            Bounds b = CarBounds(body);
            side.y = 0f; side.Normalize();
            along.y = 0f; along.Normalize();
            float half = Mathf.Abs(b.extents.x * side.x) + Mathf.Abs(b.extents.z * side.z);
            float length = Mathf.Abs(b.extents.x * along.x) + Mathf.Abs(b.extents.z * along.z);
            Transform player = null;
            RigidbodyController controller = null;
            if (Player.Controller(ref controller) != null) { player = controller.transform; }
            float best = float.MaxValue;
            string what = "nothing within 10 units";
            foreach (float f in new[] { -0.8f, 0f, 0.8f })
            {
                foreach (float h in new[] { 0.3f, 0.6f })
                {
                    Vector3 from = b.center + along * (f * length) + Vector3.up * ((h - 0.5f) * b.size.y);
                    foreach (RaycastHit hit in Physics.RaycastAll(from, side, half + 10f))
                    {
                        if (hit.collider == null || hit.collider.isTrigger || hit.transform.IsChildOf(body.transform) || (player != null && hit.transform.IsChildOf(player))) { continue; }
                        float gap = hit.distance - half;
                        if (gap < best) { best = gap; what = hit.collider.name; }
                    }
                }
            }
            return best == float.MaxValue ? what : "gap " + best.ToString("0.00", CultureInfo.InvariantCulture) + " units to " + what + " beside the booth";
        }

        // Free space between the car's side and the guard's booth at the border post: one and
        // a half tyre widths (a tyre is about 0.5 units wide).
        const float BoothGap = 0.75f;
        // More than the car's half width (2.3 units), for the first placement beside the booth.
        const float CarHalfWidthMax = 2.8f;

        // How far the booth reaches right of the guard's window (towards the lane): horizontal rays
        // from 6 units right of the window back towards it, every 0.25 units up to 4 above the road
        // (a booth without an island is met only by a narrow band) and along a car's length; the
        // hit furthest out counts. 0 (the window) without a hit.
        static float BoothFace(Vector3 window, Vector3 right, Vector3 along, float road, Rigidbody car, Transform player, out string name)
        {
            float face = float.MinValue;
            name = "no hit, the window";
            for (float h = 0.25f; h <= 4f; h += 0.25f)
            {
                foreach (float f in new[] { -5f, -2.5f, 0f, 2.5f, 5f })
                {
                    Vector3 from = window + right * 6f + along * f;
                    from.y = road + h;
                    foreach (RaycastHit hit in Physics.RaycastAll(from, -right, 8f))
                    {
                        // Floors and road surfaces (normal pointing up) are no side of the booth.
                        if (hit.collider == null || hit.collider.isTrigger || hit.normal.y > 0.7f) { continue; }
                        if ((car != null && hit.transform.IsChildOf(car.transform)) || (player != null && hit.transform.IsChildOf(player))) { continue; }
                        if (6f - hit.distance > face) { face = 6f - hit.distance; name = hit.collider.name; }
                    }
                }
            }
            return face == float.MinValue ? 0f : face;
        }

        // Once the car stands turned beside the booth: moved sideways so that its booth side is
        // BoothGap from the booth's face, then the gap reported and the border check started.
        static void FitToBooth(BorderLogic border, Collider trigger, CarLogic car, Rigidbody body, Vector3 window, Vector3 right, Vector3 along, float face)
        {
            Bounds b = CarBounds(body);
            float half = Mathf.Abs(b.extents.x * right.x) + Mathf.Abs(b.extents.z * right.z);
            float shift = face + BoothGap - (Vector3.Dot(b.center - window, right) - half);
            Action done = () =>
            {
                if (DevConsole.Instance != null) { DevConsole.Instance.Report("border post: " + SideGap(body, -right, along)); }
                if (trigger != null) { EnterBorder(border, trigger, car); }
            };
            if (Mathf.Abs(shift) < 0.02f || DevConsole.Instance == null) { done(); return; }
            DevConsole.Instance.StartCoroutine(SettleCar(body, body.position + right * shift, body.rotation, done));
        }

        // The game's border check (BorderLogic.OnTriggerEnter with the car's CarLogic collider), unless
        // the car already reaches into the trigger, where the physics step has made that call.
        static void EnterBorder(BorderLogic border, Collider trigger, CarLogic car)
        {
            if (border == null || trigger == null || car == null) { return; }
            // OnTriggerEnter answers a collider on an object tagged CarLogic; the CarLogic object
            // itself (Frame) has none, its tagged colliders sit below it.
            Collider tagged = car.collider;
            if (tagged == null)
            {
                foreach (Collider c in car.GetComponentsInChildren<Collider>())
                {
                    if (!c.isTrigger && c.gameObject.CompareTag("CarLogic")) { tagged = c; break; }
                }
            }
            if (tagged == null) { DevConsole.Instance.Report("border check not started: no collider tagged CarLogic on the car"); return; }
            DevConsole.Instance.StartCoroutine(StartBorderCheck(border, tagged));
        }

        // A teleported car does not always raise the trigger's OnTriggerEnter even inside it; a
        // second later, if the guard neither talks nor waits for papers, the game's own entry runs.
        static System.Collections.IEnumerator StartBorderCheck(BorderLogic border, Collider tagged)
        {
            yield return new WaitForSeconds(1f);
            if (border == null || tagged == null) { yield break; }
            if (border.isTalking || border.readyToTakePapers || border.readyToTakeWallet || border.borderCrossed)
            {
                DevConsole.Instance.Report("border check runs (started by the trigger)");
                yield break;
            }
            border.OnTriggerEnter(tagged);
            DevConsole.Instance.Report("border check started (" + tagged.name + ")");
        }

        // The horizontal axis of a border post (its forward or right, either way) closest to a rough
        // direction: the posts are built along their own axes, the direction away from the town
        // is only roughly along the road.
        static Vector3 PostAxis(Transform post, Vector3 rough)
        {
            rough.y = 0f;
            if (rough.sqrMagnitude < 0.01f) { rough = Vector3.forward; }
            Vector3 best = rough.normalized;
            float bestDot = -1f;
            foreach (Vector3 axis in new[] { post.forward, -post.forward, post.right, -post.right })
            {
                Vector3 flat = new Vector3(axis.x, 0f, axis.z);
                if (flat.sqrMagnitude < 0.01f) { continue; }
                float d = Vector3.Dot(flat.normalized, rough.normalized);
                if (d > bestDot) { bestDot = d; best = flat.normalized; }
            }
            return best;
        }

        // How far the car stands left of the lane's middle on the bridge.
        const float BridgeLeft = 1f;

        // Least distance from the guard's window to the car's middle, sideways. The posts' triggers lie
        // 1.6 to 3.5 m beside the window; below about 2 m the car's side met the booth and the car
        // was thrown onto its roof when it was released.
        const float BorderSideOffset = 2.3f;

        // The car's horizontal half diagonal: how far its colliders reach from their middle.
        static float CarSize(Rigidbody body)
        {
            Bounds b = CarBounds(body);
            return new Vector2(b.extents.x, b.extents.z).magnitude;
        }

        // How far the lowest corner of the car's solid colliders lies below its origin, along the
        // car's own up axis (the corners of each collider's world box, taken into the car's space;
        // for a tilted car the boxes are a little larger, which only lifts it a little more).
        static float LowestBelowOrigin(Rigidbody body)
        {
            Transform t = body.transform;
            float lowest = 0f;
            foreach (Collider c in body.GetComponentsInChildren<Collider>(true))
            {
                if (c.isTrigger || !c.enabled) { continue; }
                Bounds b = c.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                    float y = Vector3.Dot(corner - t.position, t.up);
                    if (y < lowest) { lowest = y; }
                }
            }
            return -lowest;
        }

        // The middle and half width of the car's solid colliders across its heading (along its own
        // right axis, from its origin), from the corners of each collider's world box like
        // LowestBelowOrigin; a car turned off the world's axes comes out a little wider.
        internal static void CarAcross(Rigidbody body, out float middle, out float half)
        {
            Transform t = body.transform;
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (Collider c in body.GetComponentsInChildren<Collider>(true))
            {
                if (c.isTrigger || !c.enabled) { continue; }
                Bounds b = c.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                    float x = Vector3.Dot(corner - t.position, t.right);
                    if (x < lo) { lo = x; }
                    if (x > hi) { hi = x; }
                }
            }
            if (lo > hi) { middle = 0f; half = CarHalfWidthMax / 2f; return; }
            middle = (lo + hi) / 2f;
            half = (hi - lo) / 2f;
        }

        static Bounds CarBounds(Rigidbody body)
        {
            Bounds b = new Bounds(body.position, Vector3.one * 2f);
            bool first = true;
            foreach (Collider c in body.GetComponentsInChildren<Collider>(true))
            {
                if (c.isTrigger || !c.enabled) { continue; }
                if (first) { b = c.bounds; first = false; } else { b.Encapsulate(c.bounds); }
            }
            return b;
        }

        // A point distance metres from place towards the town's centre (the hub sits at the world
        // origin's height; only the horizontal direction counts).
        static Vector3 TownSide(Vector3 place, float distance)
        {
            RouteGenerator g = Scene.Route();
            GameObject town = g == null ? null : g.spawnedHub != null ? g.spawnedHub : g.startingEnvironment;
            Vector3 centre = town != null ? town.transform.position : Vector3.zero;
            Vector3 dir = centre - place;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) { return place; }
            return place + dir.normalized * distance;
        }

        // The ground below a point, ignoring the object that is moved and the other one of player and
        // car, plus a height. The ray starts only 2 m above the point: from higher up it met roofs
        // first (the border post). ground names what was hit ("none": the point is kept).
        static Vector3 OnGround(Vector3 point, Transform moved, float height, Transform other, out string ground)
        {
            RaycastHit[] hits = Physics.RaycastAll(point + Vector3.up * 2f, Vector3.down, 60f);
            float best = float.MaxValue;
            Vector3 hit = point;
            ground = "none";
            foreach (RaycastHit h in hits)
            {
                if (h.collider == null || h.collider.isTrigger || h.transform.IsChildOf(moved) || (other != null && h.transform.IsChildOf(other))) { continue; }
                if (h.distance < best) { best = h.distance; hit = h.point; ground = h.collider.name + " at " + h.point.y.ToString("0.0", CultureInfo.InvariantCulture); }
            }
            return best < float.MaxValue ? hit + Vector3.up * height : point;
        }

        // Every border post in the scene, for checking where tp car border puts the car.
        // "border tune [<name> <value>]": the values of HelperBorderTuning (Hard mode's border
        // control), listed or one of them set for this game session.
        static string BorderTune(string[] a)
        {
            var fields = typeof(HelperBorderTuning).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            if (a.Length == 3)
            {
                foreach (var f in fields)
                {
                    if (!string.Equals(f.Name, a[1], StringComparison.OrdinalIgnoreCase)) { continue; }
                    object old = f.GetValue(null);
                    f.SetValue(null, Convert.ChangeType(Number(a[2]), f.FieldType, CultureInfo.InvariantCulture));
                    return f.Name + ": " + Convert.ToString(old, CultureInfo.InvariantCulture) + " -> " + Convert.ToString(f.GetValue(null), CultureInfo.InvariantCulture);
                }
                return "no border tuning value " + a[1];
            }
            if (a.Length != 1) { return DevHelp.Usage("border tune"); }
            var sb = new StringBuilder("border tuning (units: 1 m = 2.5)");
            foreach (var f in fields) { sb.Append("\n  ").Append(f.Name).Append(" = ").Append(Convert.ToString(f.GetValue(null), CultureInfo.InvariantCulture)); }
            return sb.ToString();
        }

        // "item kitline [<x> <y>]": the offset of Durability with decimals' repair kit line from the
        // anchor (the clone source label's x, the sell value line's height; QolDurabilityDecimals.KitLineX/Y), listed or set live.
        static string KitLine(string[] a)
        {
            if (a.Length == 3)
            {
                QolDurabilityDecimals.KitLineX = Number(a[1]);
                QolDurabilityDecimals.KitLineY = Number(a[2]);
            }
            else if (a.Length != 1) { return DevHelp.Usage("item kitline"); }
            return "kit line offset x " + QolDurabilityDecimals.KitLineX.ToString(CultureInfo.InvariantCulture) + " y " + QolDurabilityDecimals.KitLineY.ToString(CultureInfo.InvariantCulture);
        }

        // "item newspaper [<slack>]": the newspaper in the motel scene (its title text, font size, and
        // measured size), and with a number the room factor of Newspaper in every language
        // (QolNewspaperLanguages.Slack) for the running game.
        static string Newspaper(string[] a)
        {
            if (a.Length == 2) { QolNewspaperLanguages.Slack = Number(a[1]); }
            else if (a.Length != 1) { return DevHelp.Usage("item newspaper"); }
            var sb = new StringBuilder("newspaper slack " + QolNewspaperLanguages.Slack.ToString(CultureInfo.InvariantCulture));
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(global::Newspaper)))
            {
                var paper = (global::Newspaper)o;
                TMPro.TextMeshPro title = paper.title == null ? null : paper.title.GetComponent(typeof(TMPro.TextMeshPro)) as TMPro.TextMeshPro;
                sb.Append("\n").Append(paper.name).Append(" at ").Append(paper.transform.position);
                if (title != null) { sb.Append(": font ").Append(title.fontSize).Append(" spacing ").Append(title.characterSpacing).Append(" bounds ").Append(title.bounds.size).Append(" line length ").Append(title.lineLength).Append(" text \"").Append(title.text.Replace("\n", " / ")).Append("\""); }
            }
            return sb.ToString();
        }

        static string Borders()
        {
            var sb = new StringBuilder();
            foreach (BorderLogic b in UnityEngine.Object.FindObjectsOfType(typeof(BorderLogic)))
            {
                Collider c = b.collider;
                sb.Append(sb.Length > 0 ? "\n" : "").Append(b.name).Append(b.isReturnBorder ? " (return)" : "")
                    .Append(" at ").Append(At(b.transform.position)).Append(", heading ").Append(b.transform.eulerAngles.y.ToString("0", CultureInfo.InvariantCulture))
                    .Append(", parent ").Append(b.transform.parent != null ? b.transform.root.name : "-")
                    .Append(", window ").Append(b.windowRelay != null ? At(b.windowRelay.transform.position) : "-")
                    .Append(", gate ").Append(b.gate != null ? At(b.gate.transform.position) : "-")
                    .Append(", collider ").Append(c == null ? "-" : (c.isTrigger ? "trigger " : "solid ") + At(c.bounds.center) + " size " + At(c.bounds.size))
                    .Append(", crossed ").Append(b.borderCrossed)
                    .Append(b.readyToTakePapers ? ", waits for papers" : "").Append(b.readyToTakeWallet ? ", waits for the fine" : "")
                    .Append(b.awaitingFinePayment ? ", fine unpaid" : "");
                BigBorderZone.Post zone = BigBorderZone.Of(b);
                if (zone != null) { sb.Append(", zone ").Append(zone.state).Append(zone.rearms > 0 ? " (re-armed " + zone.rearms + ", last by the " + zone.lastEdge.ToString().ToLowerInvariant() + " edge)" : ""); }
            }
            return sb.Length > 0 ? sb.ToString() : "no border posts";
        }

        // The border onwards of this town (the posts without isReturnBorder), or null.
        internal static BorderLogic OnwardBorder(out string note)
        {
            return TownBorder(false, out note);
        }

        // The homebound border post of this town (BorderLogic.isReturnBorder), or null.
        internal static BorderLogic ReturnBorder(out string note)
        {
            return TownBorder(true, out note);
        }

        // The post of the wanted kind nearest to the player (else the car): once a route is made the
        // next town is loaded too, with posts of its own, and the order of FindObjectsOfType says
        // nothing about which town a post belongs to. note lists what was found.
        static BorderLogic TownBorder(bool homebound, out string note)
        {
            RigidbodyController player = null;
            Player.Controller(ref player);
            GameObject carObject = Scene.CarObject();
            Vector3? from = player != null ? player.transform.position : carObject != null ? carObject.transform.position : (Vector3?)null;
            BorderLogic pick = null;
            float best = float.MaxValue;
            int count = 0;
            foreach (BorderLogic b in UnityEngine.Object.FindObjectsOfType(typeof(BorderLogic)))
            {
                count++;
                if (b.isReturnBorder != homebound) { continue; }
                float d = from.HasValue ? (b.transform.position - from.Value).sqrMagnitude : 0f;
                if (pick == null || d < best) { pick = b; best = d; }
            }
            note = pick == null ? "" : ", border " + pick.name + (homebound ? " (return)" : "") + " of " + count;
            return pick;
        }

        // The view of the Camera views mod (V), while the player sits in the car.
        static string View(string which)
        {
            int view = which == "first" ? GfxThirdPerson.Seat : which == "third" ? GfxThirdPerson.Behind : which == "bumper" ? GfxThirdPerson.Bumper : -1;
            if (view < 0) { return DevHelp.Usage("car view"); }
            if (Camera.main == null || Camera.main.GetComponent(typeof(ThirdPersonCamera)) == null) { return "the Camera views mod is off"; }
            GfxThirdPerson.View = view;
            return "view " + which + (Player.Controller(ref viewPlayer) != null && (viewPlayer.driving || Player.IsSat(viewPlayer.seatObj)) ? "" : " (shown once the player sits in the car)");
        }

        static RigidbodyController viewPlayer;

        static void Move(Transform t, Rigidbody body, Vector3 target)
        {
            if (body != null)
            {
                // A kinematic body (the seated player) takes no velocity; PhysX logs an error for it.
                if (!body.isKinematic)
                {
                    body.velocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                }
                body.position = target;
            }
            t.position = target;
        }

        // A decimal comma counts as a point (typed in a German game).
        internal static float Number(string s)
        {
            return float.Parse(s.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        internal static string At(Vector3 p)
        {
            return p.x.ToString("0.0", CultureInfo.InvariantCulture) + " " + p.y.ToString("0.0", CultureInfo.InvariantCulture) + " " + p.z.ToString("0.0", CultureInfo.InvariantCulture);
        }
    }

    // Keeps the parked camera (cam) where it was put: set again in LateUpdate and right before it
    // renders, after the game's scripts have moved it.
    public class DevCamHold : MonoBehaviour
    {
        public Vector3 Position;
        public Quaternion Rotation;

        void LateUpdate() { Apply(); }
        void OnPreCull() { Apply(); }

        void Apply()
        {
            transform.position = Position;
            transform.rotation = Rotation;
        }
    }
}
