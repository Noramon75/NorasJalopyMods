using System;
using System.Text;

namespace NorasJalopyMods
{
    // The console's help: "help" lists every command with its short form, "help <command>" explains
    // one with its options. Kept next to the commands (DevCommands) and in the order of
    // docs/dev-console.md.
    internal static class DevHelp
    {
        sealed class Entry
        {
            internal readonly string Name;
            internal readonly string Usage;
            internal readonly string Summary;
            internal readonly string[] Details;

            internal Entry(string name, string usage, string summary, params string[] details)
            {
                Name = name;
                Usage = usage;
                Summary = summary;
                Details = details;
            }
        }

        static readonly Entry[] Entries =
        {
            new Entry("help", "help [command]", "this list, or one command explained",
                "help: every command with its short form",
                "help <command>: the command with its options, e.g. help tp"),
            new Entry("state", "state", "scene, player, car, route, town, time",
                "Prints the scene and time scale, the player's position (on foot or seated), the car's",
                "position, speed and engine, the route level (out or home), the chosen route, the weather,",
                "the town, the money, the time of day, and the main camera's clip planes."),
            new Entry("get", "get pos player|car", "position and heading",
                "get pos player: the player's position and heading",
                "get pos car: the car's position and heading",
                "Positions are world coordinates (x y z), headings degrees about the vertical."),
            new Entry("screenshot", "screenshot [name]", "saves a screenshot",
                "Saved at the end of the frame to %APPDATA%\\NorasJalopyMods\\screens\\<name>.png;",
                "without a name as shot-<time>.png."),
            new Entry("log", "log <text>", "writes a line to the log",
                "Writes the text to the log and dev-output.txt, e.g. to mark a moment."),
            new Entry("getup", "getup", "gets the player out of bed",
                "Runs the game's own getting up when the player still lies in bed. After a load or a town",
                "change the console already does this without the animations."),
            new Entry("town", "town <1-6>", "changes the town without loading",
                "1 Dresden, 2 Sturovo, 3 Letenye, 4 Dubrovnik, 5 Malko Tarnovo, 6 Istanbul.",
                "Removes the current town, sets the route level, and spawns the town as after a load:",
                "the player wakes in the motel (without animations), the car stands in front.",
                "The way is out (not home); no route is chosen. Same as tp player town <n>."),
            new Entry("tp", "tp player|car <place>", "teleports the player or the car",
                "Places (for player and car):",
                "  <x> <y> <z>   world coordinates",
                "  car           next to the car, clear of it, on the player's side",
                "  player        in front of the player (tp car player)",
                "  gate          before the town's gate (the exit home)",
                "  bridge        the bridge behind the border post onwards (Sturovo): car on it, in the lane",
                "  border        the border post onwards: car in its lane, driver at the guard's window,",
                "                the guard asks for the papers (no border in Istanbul)",
                "  segment <n>   start of road segment n (see segments)",
                "  laika         the Laika shop's counter (player only)",
                "  store         the town's shop for goods (player only)",
                "  petrol        the petrol station (stop-off): counter (player) or its stop on the road (car)",
                "  motel         the reception desk (player) or the parking zone (car)",
                "  music         no music shop exists in game 1.0 (answers so)",
                "  home          Berlin: in front of the home door (player only)",
                "  stop          the leg's stop-off, scrapyard or petrol station",
                "  wreck <n>     before the nth wreck of the leg (see wrecks)",
                "  crate <n>     before the nth crate of the leg (see crates)",
                "  destination   before the town ahead on the chosen route (car; or player)",
                "  dirt          the first dirt-road piece of the leg (_0-0_), else a dirt surface",
                "  grass         the middle of the nearest grass surface 40 units long (dust test)",
                "  town <1-6>    tp player town <n>: the same as town <n>",
                "Both land on the ground below the place, the car upright; tp player needs the player on foot.",
                "At a counter the player faces the shopkeeper; at a wreck or crate, the object."),
            new Entry("route", "route [1|2|3] | route create <d> <s> <sf> <w> <r> | route reroll", "chooses, makes, or rerolls a route",
                "route: the first route of the map; route <n>: route n of the map.",
                "  Refused when a route is chosen already; Istanbul has none on the way out.",
                "route create <d> <s> <sf> <w> <r>: makes route 1 with these values and chooses it.",
                "  d  direction   0 onwards, 1 back (not onwards from Istanbul, not back from Berlin)",
                "  s  segments    3 to 6 (70 km each; the game builds no longer routes)",
                "  sf stop        0 none, 1 scrapyard, 2 fuel station",
                "  w  weather     0 sun, 1 light rain, 2 heavy rain, 3 fog",
                "  r  road        0 good, 1 bad, 2 poor",
                "  Only in the town. A route already chosen is closed first (its segments removed).",
                "  Example: route create 0 4 2 3 1",
                "route reroll: the game's own roll of the three routes (lengths, stop-offs, weather, road),",
                "  only while no route is chosen; then prints the map."),
            new Entry("segments", "segments", "lists the road segments",
                "The spawned road segments of the leg in spawn order with their positions;",
                "the numbers are the ones tp ... segment <n> takes."),
            new Entry("borders", "borders", "lists the border posts",
                "Every border post of the scene: onwards (BorderLogic) or home (return), position,",
                "the guard's window, the gate, the trigger, and whether it was crossed."),
            new Entry("stats", "stats", "shows or hides the overview at the top right (also F9)",
                "Versions, frame rate, Mono heap and GC runs, Unity memory, process memory (working set,",
                "private, address space used, RAM load), scene and objects, screen and quality, system, GPU.",
                "Refreshed every 0.1 s (objects every 2 s). F9 works in the main menu too."),
            new Entry("cam", "cam <x y z> <tx ty tz> | cam on <name> [factor] | cam off", "parks the camera for a screenshot",
                "cam <x y z> <tx ty tz>: the camera at x y z, looking at tx ty tz (world coordinates;",
                "  find and get pos give them); mouse look is off meanwhile. cam off: back to the player.",
                "cam on <name> [factor]: looks at the object of that exact name from the camera's side,",
                "  at factor (default 3) times the size of its bounds.",
                "cam car <name> <front|back|left|right|top|below|axis|-axis> [distance]: a part of the player's car",
                "  seen from that side along the car's axes (axis: the part's own forward axis), distance in world units (default 2)."),
            new Entry("driver", "driver arm left|right|none | driver pose", "the Laika driver's arms",
                "driver arm: hides the arm and hand on that side, to judge the other one's grip on the steering wheel.",
                "driver pose: the current settings, steering wheel, grip points, and per arm shoulder, elbow, wrist, finger tip (car space).",
                "driver curl <knuckle> <finger>: bends the fingers around the rim by these angles (degrees).",
                "driver short <share>: the wrist stays this share of the hand's length short of the rim.",
                "driver twist <degrees>: turns the hands about the wheel's axis (positive: counterclockwise for the driver).",
                "driver thumb <knuckle> <joint>: bends the thumb at its two joints towards the rim (negative: away).",
                "driver elbow <degrees>: turns the elbows about the shoulder-wrist line (positive: outwards), the wrists stay.",
                "driver grip <degrees>: the grip points' angle above the horizontal (30: ten and two o'clock)."),
            new Entry("map", "map", "the travel book's three routes",
                "Per route: segments and km, stop-off and its segment, weather, road, locked.",
                "Also the level, direction, and the chosen route."),
            new Entry("shop", "shop", "goods and prices of the nearest shop",
                "The shop within 40 units: its unpurchased goods, tyres by kind and hardness,",
                "the rest by name, with count, buy and sell value."),
            new Entry("laika", "laika", "the Laika shop's offers",
                "The nearest Laika shop's catalogue page: extras, paints, pearl paints, decals, and",
                "parts, each with its price."),
            new Entry("inspect", "inspect <name> [n]", "the scripts and public fields of an object",
                "For the nth nearest active object named like the text (exact names first; not the mods'",
                "own): its path,",
                "local rotation, and per script the public fields of simple types (numbers, bools,",
                "strings, vectors, names of referenced objects, array lengths)."),
            new Entry("set", "set <name> <field> <value>", "sets a public field of an object",
                "On the nearest object named like the text (as inspect finds it): the first script with",
                "that public field of a number, bool, or string type gets the value (e.g. set Frame",
                "penaltyFare 20)."),
            new Entry("ahead", "ahead [distance] [step]", "the ground heights ahead of the car",
                "Every step units (default 20) up to distance (default 300) along the car's heading:",
                "the height of the highest solid surface there, for finding hills."),
            new Entry("save", "save inventory", "the night's inventory save with the karma roll",
                "mainMenu.SaveInventory: writes boot, roof and storage to the save and rolls the karma for",
                "unpaid goods in boot and roof (karma clears them and leaves junk). Writes the save:",
                "  only with a backup of it."),
            new Entry("guests", "guests", "the motel guests behind the doors",
                "Per motel room door: shady (money at the first knock), angry, or silent (doorKnocking)."),
            new Entry("book", "book | book open | book route <n>", "uses the travel book",
                "book: open or closed. book open: the click on the book (MapLogic.PickUp).",
                "book route <n>: the click on route n of the open page (MapRelay.LockMap)."),
            new Entry("overlay", "overlay", "the mods' on-screen text",
                "The World info lines as drawn now and the notes in the upper centre (Route info)."),
            new Entry("perf", "perf [seconds]", "frame times, for finding stutters",
                "Over the given time (default 10 s): frames, frame rate, median, 95th percentile, and slowest",
                "frame, frames over 50 and 100 ms, and when the ten slowest came."),
            new Entry("minilaika", "minilaika dump", "the car's parts as the Mini Laika takes them",
                "Writes the parts of the player's car (mesh, vertex count, materials, flags, pose in car space)",
                "as C# lines to minilaika-parts.txt next to mods.ini."),
            new Entry("dialogs", "dialogs [<seconds>|off]", "dialog lines continue by themselves",
                "dialogs <seconds>: a finished dialog line continues after that many seconds, as with Auto dialogs,",
                "whether or not the mod is on (for tests). dialogs off: as the mods say. dialogs: the current state."),
            new Entry("jit", "jit [on|off]", "methods compiled late, and how far from early code",
                "jit on: from now on every method the runtime compiles is logged with its address and the distance",
                "from the code compiled when the game started (a call across more than 2048 MiB crashes the game).",
                "jit: the count, the address range, how many lie over 1900 MiB away, the farthest, and the last 20.",
                "jit off: no logging."),
            new Entry("assets", "assets <type> <text>", "loaded objects of a Unity type by name",
                "Scene objects and assets in memory (Resources.FindObjectsOfTypeAll) of the type (GameObject,",
                "Mesh, AnimationClip, RuntimeAnimatorController, Avatar, ...) whose name contains the text."),
            new Entry("uidump", "uidump [pause|title]", "the layout of the game's menus",
                "Every menu object of the pause menu (mainMenu) or the title screen's options book",
                "(MainMenuBook), with children: active, local position, widget size and depth, screen",
                "rectangle (pixels from the bottom left), components, label text. Default: this scene's menu."),
            new Entry("uilabels", "uilabels [text]", "the visible menu labels",
                "Every visible NGUI label whose text or object name contains the text: local position,",
                "size, pivot, colour, whether it takes clicks, and its text."),
            new Entry("uiclick", "uiclick <name or text>", "a click on a menu widget",
                "A left click (OnClick) on the visible clickable widget with that object name, else the",
                "first whose label text contains the text. An entry of an open drop-down also gets the",
                "press that chooses it."),
            new Entry("scrapyard", "scrapyard", "the scrapyard's shelf slots and gate",
                "Free slots (by height), the parts that lie on the shelves with their condition,",
                "and the entrance gate's four parts and whether its lever would open it."),
            new Entry("wrecks", "wrecks", "the wrecks of the leg",
                "Per wreck (numbered as tp ... wreck <n>): position, parts with condition, tyres,",
                "licence plate, loose items near it."),
            new Entry("crates", "crates", "the crates of the leg",
                "Per crate (numbered as tp ... crate <n>): position, opened, closed, or locked, and the",
                "good inside."),
            new Entry("doors", "doors", "doors near the player",
                "Doors within 30 units: locked, open, key, and the icon of the Door icons mod."),
            new Entry("notepad", "notepad [name] | notepad ui", "the inspector notepad text of an item",
                "notepad ui: the notepad's widgets (header and titles) with position, size, pivot, overflow, font, text.",
                "For the nearest item named like the text (100 units), or the one in the hand: header,",
                "flavour, the price line as the price mods show it (and the game's own when it differs),",
                "condition."),
            new Entry("give", "give [broken|stolen|illegal] <item> [n]", "spawns an item before the player",
                "give: lists the item names; give list <text> filters them. give <item> [n]: n items",
                "  (at most 10) three units ahead; the name may be part of one (give kit lists matches).",
                "  The items are the ones the game's shops, scrapyard, wrecks, crates and the Laika",
                "  catalogue spawn, plus every other item loaded (sponge, bucket, basket, passport, ...).",
                "give broken <item>: a part at condition 0.",
                "give illegal [good]: the trade good banned at this town's border.",
                "give stolen <item>: unpaid once it lies in the boot or on the roof (cannot be taken out again).",
                "Items are purchased, in the world, loose; hold picks one up."),
            new Entry("hold", "hold <name> | hold last", "puts the nearest item into the hand",
                "What the click does: the item's PickUp (shelf, boot, ground) for the nearest item named like",
                "the text within 40 units that is not held already; refused with all three hand slots full.",
                "hold last: the item the last give made (e.g. the banned good of give illegal)."),
            new Entry("items", "items [radius]", "items near the player and in the boot",
                "Items within radius game units (default 10) and everything in the boot or on the roof:",
                "name, where (world, hand, boot, roof), distance, condition, sell and buy value."),
            new Entry("find", "find <text>", "lists active objects named like the text",
                "At most 12 active game objects whose name contains the text: path, position, size,",
                "and for one with a renderer whether it is on and seen by a camera, with its bounds."),
            new Entry("aim", "aim <text>", "turns the player towards an object",
                "The nearest object named like the text (as inspect finds it): the player turns and the",
                "camera tilts so that the crosshair is on the middle of the object, e.g. to show its notepad."),
            new Entry("submesh", "submesh <text> <index|all>", "draws only one submesh of an object",
                "The nearest object named like the text: only that submesh stays visible (the others get a transparent",
                "material), to see which part of a mesh it is; all: every submesh again."),
            new Entry("hud", "hud pos [element] | hud <element> pos <x> <y> <z> | hud <element> tilt <roll> <pitch> <yaw> | hud <element> x|y|z|roll|pitch|yaw <value> | hud <element> size <zoom> | hud scale <s> | hud flat <f> | hud light <f> | hud state | hud rebuild", "Camera views: instruments, for trying",
                "Elements speed, fuel, clock, dash. pos: the element's middle in front of the camera (camera space, world units);",
                "tilt: turned from the driver's view of it (degrees); size: zoom factor (decimals);",
                "flat: depth kept along the camera's forward (1: all); light: brightness of the copies, drawn without the scene's lights (1: texture times colour);",
                "hud pos: the element's values, or every element's; state: per element shown, renderers on, place."),
            new Entry("tree", "tree <text> [depth]", "the objects below the nearest one named like the text",
                "Depth levels deep (default 3): name, active state, local position, and for a renderer",
                "its mesh with vertex and submesh count and its materials."),
            new Entry("car", "car | car <value> <n>", "the car's state, or one value set",
                "car: engine, key, speed, odometer; fuel, mix, battery, water; condition of each part",
                "  and tyre; doors, boot, bonnet, dirt, weight and mass; exhaust smoke, ground, dust.",
                "car fuel|mix|water|battery|condition|tyres|dirt|odometer <n>: sets it (condition and",
                "  tyres: all at once, at most their durability; tyres apply it as wear does; dirt 0..1).",
                "car drop <height> <spin>: lifted by height units and let fall, rolling at spin rad/s",
                "  about its forward axis; its tilt is sampled every 0.1 s for 1.5 s.",
                "car xray on|off: every mesh of the car off except the steering wheel and the driver figure."),
            new Entry("click", "click <name> [n] [method]", "clicks an object as the player does",
                "Sends the click message (Trigger, or the method given, e.g. ActionRelay) to the nearest",
                "(or nth nearest) active object within 30 units whose name contains the text (or that has",
                "a script of that name, e.g. click BedLogic) and that answers the method; the answer names",
                "its scripts. doors lists doors nearest first."),
            new Entry("engine", "engine on|off", "starts or stops the engine",
                "Does what the ignition does around the engine and turns the ignition to position 1 or 0, so the fuel gauge shows the tank and the digital dash the parts (no key or seat needed)."),
            new Entry("use", "use <part>", "uses the item in the hand on a car part",
                "part: engine, carburettor, airfilter, coil, tank, battery, water, or a tyre fl, fr, rl, rr;",
                "  with the sponge a body section: frontFrame, rearFrame, leftFrontFrame, leftDoorFrame,",
                "  leftRearFrame, rightFrontFrame, rightDoorFrame, rightRearFrame (one wipe).",
                "As the click on the part with the item in the hand: the held tyre repair kit (tyres) or",
                "repair kit or tool rack spanner (parts) repairs it (with its animation; car shows the",
                "result a moment later)."),
            new Entry("speed", "speed [s]", "samples the speed",
                "The car's speed (as the game counts it) every 0.5 s for s seconds (default 5)."),
            new Entry("time", "time <hour>", "sets the time of day",
                "Hour as a decimal number, e.g. time 21.5; the light follows with the game's transitions."),
            new Entry("money", "money <amount>", "sets the money in the wallet",
                "Sets the wallet to the amount, e.g. money 500; with Money with cents on also the cents, e.g. money 12.34."),
            new Entry("sit", "sit", "sits down in the driver's seat",
                "A click on the driver's seat, as the player does it."),
            new Entry("getout", "getout", "gets out of the car",
                "Opens the driver's door if needed and gets out through it, as the player does (not while driving)."),
            new Entry("drive", "drive", "takes the wheel (driving mode)",
                "A click on the steering wheel; refused for the same reasons as in the game",
                "(e.g. not seated)."),
            new Entry("view", "view first|third|bumper", "switches the view in the car",
                "view third: behind the car, view bumper: in front of the front number plate, view first: back to the first person.",
                "Needs the mod Camera views; shown once the player sits in the car."),
            new Entry("mods", "mods [filter] | mods reload", "the mod settings, one line per mod",
                "mods: every mod as key=value kind applies name, in catalog order",
                "  value: 1 or 0, or the option as mods.ini stores it",
                "  kind: onoff, inverted (1 = the switch off), threeway, list",
                "  applies: now, next-scene, next-generation (when a change takes effect)",
                "mods <filter>: only mods whose key, tab, category, or name contains the text",
                "mods reload: reads mods.ini again"),
            new Entry("mod", "mod <key> [value]", "shows or changes one mod",
                "mod <key>: the mod's line as mods lists it",
                "mod <key> <value>: on, off, 1, 0, or an option; checked and written as in the app",
                "  answers: ok key=value applies=<when> [also=<keys switched on as required>]",
                "           refused key: <reason>"),
        };

        // "help" or "help <command>".
        internal static string Text(string[] a)
        {
            if (a.Length < 2)
            {
                var sb = new StringBuilder("commands (help <command> explains one):");
                foreach (Entry e in Entries) { sb.Append('\n').Append(e.Usage).Append(" - ").Append(e.Summary); }
                return sb.ToString();
            }
            Entry entry = Find(a[1]);
            if (entry == null) { return "no command " + a[1] + "; type help"; }
            return entry.Usage + "\n" + string.Join("\n", entry.Details);
        }

        // The short form of a command, for answers to a wrong call.
        internal static string Usage(string name)
        {
            Entry e = Find(name);
            return e == null ? name : e.Usage + " (help " + e.Name + ")";
        }

        static Entry Find(string name)
        {
            foreach (Entry e in Entries)
            {
                if (string.Equals(e.Name, name, StringComparison.OrdinalIgnoreCase)) { return e; }
            }
            return null;
        }
    }
}
