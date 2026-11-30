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
                "the town, the time of day, and the main camera's clip planes."),
            new Entry("get", "get pos player|car", "position and heading",
                "get pos player: the player's position and heading",
                "get pos car: the car's position and heading",
                "Positions are world coordinates (x y z), headings degrees about the vertical."),
            new Entry("screenshot", "screenshot [name]", "saves a screenshot",
                "Saved at the end of the frame to %APPDATA%\\NorasJalopyMods\\screens\\<name>.png;",
                "without a name as shot-<time>.png."),
            new Entry("log", "log <text>", "writes a line to the log",
                "Writes the text to the log and dev-output.txt, e.g. to mark a step of a test."),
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
                "  border        the border post onwards: car in its lane, driver at the guard's window,",
                "                the guard asks for the papers (no border in Istanbul)",
                "  segment <n>   start of road segment n (see segments)",
                "  town <1-6>    tp player town <n>: the same as town <n>",
                "Both land on the ground below the place, the car upright; tp player needs the player on foot."),
            new Entry("route", "route [1|2|3] | route create <d> <s> <sf> <w> <r>", "chooses or makes a route",
                "route: the first route of the map; route <n>: route n of the map.",
                "  Refused when a route is chosen already; Istanbul has none on the way out.",
                "route create <d> <s> <sf> <w> <r>: makes route 1 with these values and chooses it.",
                "  d  direction   0 onwards, 1 back (not onwards from Istanbul, not back from Berlin)",
                "  s  segments    3 to 6 (70 km each; the game builds no longer routes)",
                "  sf stop        0 none, 1 scrapyard, 2 fuel station",
                "  w  weather     0 sun, 1 light rain, 2 heavy rain, 3 fog",
                "  r  road        0 good, 1 bad, 2 poor",
                "  Only in the town. A route already chosen is closed first (its segments removed).",
                "  Example: route create 0 4 2 3 1"),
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
            new Entry("cam", "cam <x y z> <tx ty tz> | cam off", "parks the camera for a screenshot",
                "cam <x y z> <tx ty tz>: the camera at x y z, looking at tx ty tz (world coordinates;",
                "  find and get pos give them); mouse look is off meanwhile. cam off: back to the player."),
            new Entry("find", "find <text>", "lists active objects named like the text",
                "At most 12 active game objects whose name contains the text: path, position, size,",
                "and for one with a renderer whether it is on and seen by a camera, with its bounds."),
            new Entry("time", "time <hour>", "sets the time of day",
                "Hour as a decimal number, e.g. time 21.5; the light follows with the game's transitions."),
            new Entry("money", "money <amount>", "sets the money in the wallet",
                "Sets the wallet to the amount, e.g. money 500."),
            new Entry("sit", "sit", "sits down in the driver's seat",
                "A click on the driver's seat, as the player does it."),
            new Entry("drive", "drive", "takes the wheel (driving mode)",
                "A click on the steering wheel; refused for the same reasons as in the game",
                "(e.g. not seated)."),
            new Entry("view", "view first|third", "switches the view in the car",
                "view third: third-person view, view first: back to the first person.",
                "Needs the mod Third-person view; shown once the player sits in the car."),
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
