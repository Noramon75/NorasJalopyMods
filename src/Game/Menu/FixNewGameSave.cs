namespace NorasJalopyMods
{
    // Fix: Statistics and parts kept by a new game (key NewGameSaveFix). MainMenuClickers.EraseSaveData,
    // called by both ways to start a new game, deletes the keys of the old game but not the
    // statistics (steps, fuel used, tyres popped, top speed, repair kits used), the cleaning
    // counter, the parts' original-part flags, the licence plate, and the stolen goods flag
    // (docs/game/menu.md). They load into the new game, where the cleaning achievement can come
    // early. With the fix EraseSaveData also deletes those keys (FixNewGameSaveRules.Keys).
    public static class FixNewGameSave
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.NewGameSaveFix);

        // Postfix of MainMenuClickers.EraseSaveData.
        public static void Erase(MainMenuClickers menu)
        {
            if (!on.On) { return; }
            foreach (string key in FixNewGameSaveRules.Keys)
            {
                if (ES2.Exists(key)) { ES2.Delete(key); }
            }
        }
    }
}
