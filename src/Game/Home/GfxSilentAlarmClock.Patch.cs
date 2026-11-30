using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of GfxSilentAlarmClock: catalog entry and patch sites (game side: Home/GfxSilentAlarmClock.cs).
    internal static class GfxSilentAlarmClockPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.SilentAlarmClock, Name = "Silent alarm clock", Tab = ModTab.Graphics, Category = "Sounds",
            Description = "Silences the alarm clock at home when the game starts.",
        };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["SilentAlarmClock"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["SilentAlarmClock"] = ReplaceCall(FindMethod(module, "AlarmClock", "Start"), "AlarmClock", "AlarmGo", refs.Get("GfxSilentAlarmClock", "Alarm"));
        }
    }
}
