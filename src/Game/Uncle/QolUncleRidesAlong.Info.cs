namespace NorasJalopyMods
{
    // Catalog entry of QolUncleRidesAlong, compiled into the app and the game (game side: Uncle/QolUncleRidesAlong.cs).
    internal static class QolUncleRidesAlongInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.UncleRidesAlong, Name = "Uncle rides along", Tab = ModTab.QualityOfLife, Category = "Uncle",
            Description = "After the story, the uncle sits in the passenger seat again. His suitcase there is hidden.",
            Help = "Starts the next time you load the game after the story has ended. He does not talk.\n\nThe suitcase holds the uncle's letters; while it is hidden they cannot be read.",
            Achievements = "May prevent: the letter achievements, as long as stamps are missing in the diary.",
            Applies = ModApplies.NextScene,
        };
    }
}
