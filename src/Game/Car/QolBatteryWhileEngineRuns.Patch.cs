using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolBatteryWhileEngineRuns: catalog entry (game side: Car/QolBatteryWhileEngineRuns.cs).
    internal static class QolBatteryWhileEngineRunsPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.BatteryWhileEngineRuns, Name = "No battery drain while the engine runs", Tab = ModTab.QualityOfLife, Category = "Car",
            Description = "Prevents battery drain while the engine is running.",
            Conflicts = { new ModConflict(ModKeys.NoDrainBattery, "Unlimited battery charge already keeps the charge in every case.") }
        };
    }
}
