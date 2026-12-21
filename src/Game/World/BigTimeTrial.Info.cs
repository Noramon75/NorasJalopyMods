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
            Description = "After the story, every leg is a time trial. The time shows at the top, the best times in the travel book.",
            Help = "The clock runs from town to town: on the way out from the border to the next town's gate, on the way home from the gate to the next border.\n\nSome mods are not allowed while Time trial is on, and Oil behaves more realistically is required; a leg that breaks this sets no record.\n\nThe records are a personal list, not a leaderboard.",
        };
    }
}
