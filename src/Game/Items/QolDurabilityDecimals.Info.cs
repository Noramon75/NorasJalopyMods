namespace NorasJalopyMods
{
    // Catalog entry of QolDurabilityDecimals, compiled into the app and the game (game side: Items/QolDurabilityDecimals.cs).
    internal static class QolDurabilityDecimalsInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.DurabilityDecimals, Name = "Durability with decimals", Tab = ModTab.QualityOfLife, Category = "Items",
            Description = "Shows the condition of car parts and tyres with one decimal in the inspector notepad, and the budget a repair kit has left.",
            Help = "The notepad of a car part or tyre shows its condition with one decimal instead of a whole number.\n\nThe notepad of a repair kit gets an extra line at the bottom right, \"remaining: 2.4\": the repair budget the kit has left (it starts at 3.0 and each repair uses what it restores, at most 1.0). The tool rack, the tyre repair kit, and an unlimited repair kit show no such line.",
        };
    }
}
