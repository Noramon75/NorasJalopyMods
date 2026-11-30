using static NorasJalopyMods.ModLog;
namespace NorasJalopyMods
{
    // No battery drain while the engine runs: of the battery sites of No Drain (hook WearSites)
    // only the horn drains while the engine runs; the others drain only with the engine off.
    public static class QolBatteryWhileEngineRuns
    {
        const int Battery = 4;
        static bool? whileRunning;
        static CarLogic car;

        internal static bool KeepWhileRunning(int category, float amount)
        {
            if (category != Battery || amount == 0f) { return false; }
            if (whileRunning == null) { whileRunning = Settings.On(ModKeys.BatteryWhileEngineRuns); }
            if (!whileRunning.Value) { return false; }
            if (!EngineRunning()) { return false; }
            Log(Level.Trace, "Battery keeps its charge while the engine runs");
            return true;
        }

        // Engine calls (FindObjectOfType, UnityEngine.Object ==) in their own method: a method that
        // calls the engine cannot even be compiled outside Unity, and the offline tests call SubF.
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static bool EngineRunning()
        {
            if (car == null) { car = UnityEngine.Object.FindObjectOfType(typeof(CarLogic)) as CarLogic; }
            return car != null && car.engineOn;
        }
    }
}
