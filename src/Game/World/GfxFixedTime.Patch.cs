using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of GfxFixedTime: catalog entry and patch sites (game side: World/GfxFixedTime.cs).
    internal static class GfxFixedTimePatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.FixedTime, Name = "Fixed time of day", Tab = ModTab.Graphics, Category = "Time of day", Warning = true,
            WarningText = "Untested combinations of time and weather may light the scene oddly.",
            Description = "Stops the clock at the chosen hour: sun, light, sky, and the clocks stay there. Sleeping still counts the days.",
            SwitchWithList = true,
            Options = FixedTimeOptions(),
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
