using System.Collections.Generic;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Road: which road qualities can occur. RouteGenerator.GetRoadCondition sets the thresholds
    // goodRoadConditionChance and poorRoadConditionChance for the route level and direction and
    // ends with GetPrecipitation, whose GetRoute1 -> 2 -> 3 roll each route's road (0..100: good up
    // to good, poor up to poor, bad above). The patch calls Roll instead of that GetPrecipitation,
    // so the thresholds can be changed first. SetRoadConditions applies the rolled code of the
    // chosen route (no new roll), so map icon and road agree. Hard mode (BigHardMode) sets its own
    // road qualities through the same roll.
    public static class CheatRoad
    {
        // mods.ini keys in band order (good, poor, bad); "1" = the quality is left out.
        static readonly ModSwitch[] exclude = { new ModSwitch(ModKeys.RoadNoGood), new ModSwitch(ModKeys.RoadNoPoor), new ModSwitch(ModKeys.RoadNoBad) };
        static readonly string[] Names = { "good", "poor", "bad" };

        public static void Roll(RouteGenerator rg)
        {
            // Hard mode's road qualities win over the switches (both only together with the debug
            // option that lifts Hard mode's locks).
            bool hard = BigHardMode.On;
            bool[] allowed = hard ? BigHardModeRules.RoadAllowed(BigHardMode.HardLevel) : new bool[3];
            if (!hard) { for (int i = 0; i < 3; i++) { allowed[i] = !exclude[i].On; } }
            // The bad band has no threshold of its own: it runs from poor to 100.
            int[] t = CheatWeatherRules.Thresholds(new[] { rg.goodRoadConditionChance, rg.poorRoadConditionChance, 100 }, allowed);
            if (t != null)
            {
                rg.goodRoadConditionChance = t[0];
                rg.poorRoadConditionChance = t[1];
                var names = new List<string>();
                for (int i = 0; i < 3; i++) { if (allowed[i]) { names.Add(Names[i]); } }
                Log(hard ? Level.Debug : Level.Info, (hard ? "Hard mode" : "Road") + ": only " + string.Join(", ", names.ToArray()) + " roads for the next routes");
            }
            rg.GetPrecipitation();
        }
    }
}
