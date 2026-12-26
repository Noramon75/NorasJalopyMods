namespace NorasJalopyMods
{
    // Catalog entries of CheatRoad, compiled into the app and the game (game side: World/CheatRoad.cs).
    internal static class CheatRoadInfo
    {
        // One switch per road quality, on = it can occur (the game's default), in the order of the game's
        // road code (0 good, 1 poor, 2 bad). Named "Road: <quality>" so the three sort together in the
        // category World; the app shows them under the heading "Road" without the prefix.
        internal static readonly ModInfo[] Infos =
        {
            Road(ModKeys.RoadNoGood, "Good", 0),
            Road(ModKeys.RoadNoPoor, "Poor", 1),
            Road(ModKeys.RoadNoBad, "Bad", 2),
        };

        static ModInfo Road(string key, string name, int code) => new ModInfo
        {
            Key = key, Name = "Road: " + name, Tab = ModTab.Cheats, Category = "World", Inverted = true, Order = code,
            Description = "Makes " + name.ToLowerInvariant() + " roads possible when the game rolls a route.",
            KeepOne = "at least one road quality has to stay possible.",
            // Applies to what is generated afterwards: the road quality is rolled for each new route.
            Applies = ModApplies.NextGeneration,
        };
    }
}
