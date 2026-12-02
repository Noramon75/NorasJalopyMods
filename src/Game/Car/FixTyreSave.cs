namespace NorasJalopyMods
{
    // Fix: Removed tyres in the save (key TyreSaveFix). CarPerformance.LoadTyreComponents puts a
    // tyre on every hub whose saved tyre ID is not 0 and bricks under the hub at 0 (no tyre). When a
    // tyre is missing, mainMenu.SaveData saves 222 instead of 0: for the front wheels as the tyre ID
    // (flWheelID, frWheelID), which the loader takes as a tyre (out of the catalogue's range, so
    // type 1), and for the rear wheels under the condition key (rlWheelCondition, rrWheelCondition),
    // so the rear tyre ID keeps the removed tyre's and its condition no longer loads (an int under a
    // float key). A removed tyre came back after loading, new (docs/game/car.md). With the fix a
    // missing tyre is saved as tyre ID 0 under the right key, and the front 222 of older saves is
    // read as 0.
    public static class FixTyreSave
    {
        const int Marker = 222;

        static readonly ModSwitch on = new ModSwitch(ModKeys.TyreSaveFix);

        // Replaces ES2.Save<int>(222, key) of a missing tyre in mainMenu.SaveData.
        public static void SaveMissing(int marker, string key)
        {
            if (!on.On) { ES2.Save(marker, key); return; }
            ES2.Save(0, key.Replace("WheelCondition", "WheelID"));
        }

        // Prefix of CarPerformance.LoadTyreComponents: the front marker of older saves means no tyre.
        public static void BeforeLoad(CarPerformance perf)
        {
            if (!on.On || perf == null) { return; }
            if (perf.flTyreID == Marker) { perf.flTyreID = 0; }
            if (perf.frTyreID == Marker) { perf.frTyreID = 0; }
            if (perf.rlTyreID == Marker) { perf.rlTyreID = 0; }
            if (perf.rrTyreID == Marker) { perf.rrTyreID = 0; }
        }
    }
}
