namespace NorasJalopyMods
{
    // Catalog entry of BigTimeTrial, compiled into the app and the game (game side: World/BigTimeTrial.cs).
    internal static class BigTimeTrialInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.TimeTrial, Name = "Time trial", Tab = ModTab.BigMods, Category = "World",
            // The mods that block a record (BigTimeTrialRules.BlockingKeys) are turned off and locked while Time trial is on.
            Locks = BigTimeTrialRules.BlockingKeys,
            Description = "After the story, every leg is a time trial: the running time shows at the top, the best time per kind of leg is kept and shown in the travel book.",
            Help = "Only once the uncle's story is finished.\n\n"
                + "The clock runs from town to town: every town has a line at each end of its road, one at its gate where the road from the previous town arrives and one behind its border toward the next town. On the way out it starts at the line behind the border and stops at the next town's gate; on the way home it starts at the gate and stops at the line before the next town's border check, so towns and border checks are never timed. From and into Berlin the line is on the road just before the house; at Istanbul it is on the motorway just before the exit to the town. Once a route is chosen, a green wall marks the start line until the run starts and a chequered wall the finish line until it ends. It is real time; only the pause menu stops it. Loading a game, sleeping, or another route on the way ends the run without a time.\n\n"
                + "A record is kept per leg and length: from, to, and the route's length. The weather, road, and traffic density of the run that set it are kept with it, but make no record of their own. The travel book shows each route's record under its symbols, with the weather, road, and traffic density of that run (--:--.-- when there is none); routes 2 and 3 move down a little to make room. Between the stats and the stamps the travel book has six more spreads, one per leg (Berlin - Dresden to Malko Tarnovo - Istanbul): the way out on the left page, the way home on the right, every length with its best time and the icons of that run; these pages are there while Time trial is on, also before the story's end. The records are in %APPDATA%\\NorasJalopyMods\\timetrial.txt, for all saves.\n\n"
                + "Mods that make the car faster or spare it breakdowns and stops (more power, less or no tipping, weightless items, no wear or drain, the repair kit cheats, a car that never gets dirty), and the Weather and Road filters (so every leg gets the game's own weather and road), are reset to their default when Time trial is switched on and stay locked while it is on. A short check at the start of each drive looks whether fuel, parts, and tyres wear as they should; it catches only the obvious cases. The records are a personal list, not a leaderboard. The locks and the check always apply; only the debug console build of the app has an option on its tab Debug that lifts both, for testing.",
        };
    }
}
