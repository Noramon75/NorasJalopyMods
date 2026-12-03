namespace NorasJalopyMods
{
    // Fix: Statistics and parts kept by a new game (docs/game/menu.md): the save keys a new game
    // clears besides those MainMenuClickers.EraseSaveData already deletes. Only state of the old
    // game that a fresh install does not have. Settings (options, key bindings, language, display),
    // the odometer, and everything else the game keeps across games stay out. Engine-free so the
    // app-side tests can check it.
    internal static class FixNewGameSaveRules
    {
        public static readonly string[] Keys =
        {
            // Statistics shown on the statistics board.
            "footStepsCounter", "fuelUsedStats", "tyrePoppedStats", "topSpeedStats", "repairKitsUsedStats",
            // Times the car was cleaned (Proud Owner achievement).
            "cleanedTimes",
            // Whether each fitted part is the car's original one (Purist achievement).
            "carEnginePurist", "ignitionCoilPurist", "fuelTankPurist", "carburettorPurist", "airFilterPurist", "waterTankPurist", "batteryPurist",
            "flTyrePurist", "frTyrePurist", "rlTyrePurist", "rrTyrePurist",
            // The car's licence plate, chosen at random when missing.
            "plateStringID", "plateStringIDDate",
            // Stolen goods waiting to be swapped overnight.
            "savedStolenGoods",
        };
    }
}
