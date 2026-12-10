namespace NorasJalopyMods
{
    // Catalog entry of BigTimeTrial, compiled into the app and the game (game side: World/BigTimeTrial.cs).
    internal static class BigTimeTrialInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.TimeTrial, Name = "Time trial", Tab = ModTab.BigMods, Category = "World",
            // The mods that block a record (BigTimeTrialRules.BlockingKeys) are turned off and locked while Time trial is on;
            // the mods it needs (BigTimeTrialRules.RequiredKeys) are turned on and kept on.
            Locks = BigTimeTrialRules.BlockingKeys,
            LockRequires = BigTimeTrialRules.RequiredKeys,
            Description = "After the story, every leg is a time trial: the running time shows at the top, the best time per kind of leg is kept and shown in the travel book.",
            Help = "Only after the uncle's story is finished.\n\n"
                + "The clock runs from town to town: on the way out from the line behind the border to the next town's gate, on the way home from the gate to the line before the next border check. The best time per leg and route length is kept and shown in the travel book.\n\n"
                + "Some mods are not allowed while Time trial is on, and Realistic oil is required; a leg that breaks this sets no record.\n\n"
                + "The records are a personal list (timetrial.txt in the settings folder), not a leaderboard.",
        };
    }
}
