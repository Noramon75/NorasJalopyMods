namespace NorasJalopyMods
{
    // Catalog entries of CheatRoad, compiled into the app and the game (game side: World/CheatRoad.cs).
    internal static class CheatRoadInfo
    {
        // One switch per road quality, on = it can occur (the game's default).
        // Named "Road: <quality>" so the three sort together in the category World.
        internal static readonly ModInfo[] Infos =
        {
            Road(ModKeys.RoadNoGood, "Good"),
            Road(ModKeys.RoadNoPoor, "Poor"),
            Road(ModKeys.RoadNoBad, "Bad"),
        };

        static ModInfo Road(string key, string name) => new ModInfo
        {
            Key = key, Name = "Road: " + name, Tab = ModTab.Cheats, Category = "World", Inverted = true, Description = "",
            KeepOne = "at least one road quality has to stay possible.",
            // Applies to what is generated afterwards: the road quality is rolled for each new route.
            Applies = ModApplies.NextGeneration,
        };
    }
}
