using System.Collections.Generic;
using System.Globalization;

namespace NorasJalopyMods
{
    // Catalog entry of GfxFixedTime, compiled into the app and the game (game side: World/GfxFixedTime.cs).
    internal static class GfxFixedTimeInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.FixedTime, Name = "Fixed time of day", Tab = ModTab.Graphics, Category = "World", Warning = true,
            WarningText = "Untested combinations of time and weather may light the scene oddly.",
            Description = "Stops the clock at the chosen hour: sun, light, sky, and the clocks stay there. Sleeping still counts the days.",
            SwitchWithList = true,
            DefaultOption = "12",
            Options = FixedTimeOptions(),
            Applies = ModApplies.NextScene,
        };

        // "game" (switch off), then the 24 full hours.
        static List<ModOption> FixedTimeOptions()
        {
            var options = new List<ModOption> { new ModOption("game", "game") };
            for (int h = 0; h < 24; h++) { options.Add(new ModOption(h.ToString(CultureInfo.InvariantCulture), h.ToString("00", CultureInfo.InvariantCulture) + ":00")); }
            return options;
        }
    }
}
