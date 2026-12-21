using System.Collections.Generic;

namespace NorasJalopyMods
{
    // Catalog entry of CheatHighAcceleration, compiled into the app and the game (game side: Driving/CheatHighAcceleration.cs).
    internal static class CheatHighAccelerationInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.HighAcceleration, Name = "Acceleration boosted", Tab = ModTab.Cheats, Category = "Driving", Warning = true,
            WarningText = "Wheels may spin, and the car is hard to control on wet roads.",
            Description = "The car accelerates as many times as fast as chosen (1.5 to 5), forwards and in reverse, and a push by hand moves it as many times as hard; the top speeds stay the same.",
            SwitchWithList = true,
            DefaultOption = CheatHighAccelerationRules.Default,
            Options = FactorOptions(),
            // Both raise the same torque; together uphill they gave up to 4.5 times.
            Conflicts =
            {
                new ModConflict(ModKeys.SlopeAssist, "Acceleration boosted already gives the car more power uphill too."),
                new ModConflict(ModKeys.MinUphillSpeed, "Acceleration boosted already gives the car more power uphill too."),
            },
        };

        // "game" (switch off), then the factors.
        static List<ModOption> FactorOptions()
        {
            var options = new List<ModOption> { new ModOption("game", "game") };
            foreach (string f in CheatHighAccelerationRules.Factors) { options.Add(new ModOption(f, f + "x")); }
            return options;
        }
    }
}
