namespace NorasJalopyMods
{
    // Catalog entry of FixFlickerOption, compiled into the app and the game (game side: Car/FixFlickerOption.cs).
    internal static class FixFlickerOptionInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.FlickerOptionFix, Name = "Fix: Flickering lights option for the headlight", Tab = ModTab.Fix, Category = "Car", Group = FixGroup.Save,
            Description = "The game's option to prevent flickering lights also stops the right headlight's flicker when the headlights are switched on.",
            // Read each time the headlights are switched on.
            Applies = ModApplies.Now,
        };
    }
}
