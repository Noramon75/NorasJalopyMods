namespace NorasJalopyMods
{
    // Catalog entry of QolMotelRoom1A, compiled into the app and the game (game side: Motel/QolMotelRoom1A.cs).
    internal static class QolMotelRoom1AInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.MotelRoom1A, Name = "Always room 1A", Tab = ModTab.QualityOfLife, Category = "Motel",
            Description = "Always assigns motel room 1A.",
            // Applies to what is generated afterwards: the room is rolled when the motel is set up.
            Applies = ModApplies.NextGeneration,
        };
    }
}
