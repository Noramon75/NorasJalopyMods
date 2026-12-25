using System;
using System.Collections;
using System.IO;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Fast start of a test build (debug console only): continues the save from the title screen
    // without the book and the "Continue" click. Opt in with the file
    // autostart.txt in the settings folder (%APPDATA%\NorasJalopyMods\debug); without it the title screen stays as it is.
    // The file is deleted when it is read, so it works for one game start; its content is a list of
    // words, empty meaning "continue":
    // - continue: loads the game scene as the "Continue" page of the book does (MainMenuClickers.
    //   ContinueGame sends CloseEyes to the book, the eyelids close, and MainMenuBook.LoadNewGame,
    //   which the eyelid tween calls at its end, runs Application.LoadLevel(2), the game scene).
    //   The eyelids are skipped and LoadNewGame is called directly. It runs a few frames after the
    //   title screen's start, so Pre-compile (MenuStart, which runs first, at the start of
    //   MainMenuBook.Start) is finished and the title screen has set itself up.
    // - english: switches the game's language to English (Language.SwitchLanguage, the call of the
    //   language page's flag; the game remembers the choice in the player preference
    //   M2H_lastLanguage) before the title screen reads it.
    // - language:<code> (e.g. language:DE): the language page (TitleFadeIn, the scene before the title
    //   screen) goes on by itself, as a click on that flag does.
    // From LanguagePage.Attach (the word language only; the file stays for the title screen) and
    // MenuStart.Attach, after the console has started.
    static class DevAutoStart
    {
        const string FileName = "autostart.txt";
        // Frames to wait before loading: the game's own MainMenuBook.Start (the original code
        // after the mods' prefix) has run by then.
        const int WaitFrames = 3;

        const string LanguageWord = "language:";

        // True when the page goes on by itself.
        internal static bool LanguagePage(TitleFadeIn page)
        {
            string path = SettingsFolder.File(FileName);
            if (page == null || !File.Exists(path)) { return false; }
            foreach (string word in File.ReadAllText(path).Split(new[] { ' ', '\t', '\r', '\n', ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (!word.ToLowerInvariant().StartsWith(LanguageWord)) { continue; }
                // The game's handlers of the flags: LanguageDESelected, LanguagePT_BRSelected, ...
                string handler = "Language" + word.Substring(LanguageWord.Length).ToUpperInvariant() + "Selected";
                if (typeof(TitleFadeIn).GetMethod(handler) == null) { Log(Level.Warn, "autostart: no language " + word); return false; }
                Log(Level.Debug, "autostart: language page: " + handler);
                page.SendMessage(handler);
                return true;
            }
            return false;
        }

        internal static void Menu(MainMenuBook menu)
        {
            string path = SettingsFolder.File(FileName);
            if (!File.Exists(path)) { return; }
            string text;
            try
            {
                text = File.ReadAllText(path);
                File.Delete(path);
            }
            catch (Exception e)
            {
                DevConsole.Say("autostart: " + FileName + " not read: " + e.Message);
                return;
            }
            string[] words = text.Split(new[] { ' ', '\t', '\r', '\n', ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
            bool english = Has(words, "english");
            bool load = words.Length == 0 || Has(words, "continue");
            // "gamewake": this game session wakes the player with the game's own animations (to compare).
            // "stats": the F9 overview is on from the start.
            if (Has(words, "stats")) { AutoStats.Attach(); AutoStats.Instance.Level = AutoStatsRules.Full; }
            // "jit": the console's jit log (DevJit) runs from the title screen on, so the methods the
            // game scene's start compiles are in it.
            if (Has(words, "jit")) { DevConsole.Say(DevJit.Run(new[] { "jit", "on" })); }
            if (Has(words, "gamewake")) { DevConsole.KeepGameWake = true; DevConsole.Say("autostart: the game's own wake-ups for this game start"); }
            foreach (string word in words)
            {
                if (word.ToLowerInvariant() != "english" && word.ToLowerInvariant() != "continue" && word.ToLowerInvariant() != "gamewake" && word.ToLowerInvariant() != "stats" && word.ToLowerInvariant() != "jit" && !word.ToLowerInvariant().StartsWith(LanguageWord)) { DevConsole.Say("autostart: unknown word \"" + word + "\" ignored"); }
            }
            if (english) { SwitchToEnglish(); }
            if (!load) { return; }
            if (DevConsole.Instance == null) { DevConsole.Say("autostart: no console, the title screen stays"); return; }
            DevConsole.Instance.StartCoroutine(Load(menu));
        }

        static bool Has(string[] words, string word)
        {
            foreach (string w in words) { if (w.ToLowerInvariant() == word) { return true; } }
            return false;
        }

        static void SwitchToEnglish()
        {
            try
            {
                if (Language.CurrentLanguage() == LanguageCode.EN) { DevConsole.Say("autostart: language is English already"); return; }
                bool done = Language.SwitchLanguage(LanguageCode.EN);
                DevConsole.Say("autostart: language switched to English: " + done);
            }
            catch (Exception e) { DevConsole.Say("autostart: language not switched: " + e.Message); }
        }

        static IEnumerator Load(MainMenuBook menu)
        {
            for (int i = 0; i < WaitFrames; i++) { yield return null; }
            if (menu == null || Application.loadedLevelName == "Scn2_CheckpointBravo")
            {
                DevConsole.Say("autostart: the title screen is gone, nothing to load");
                yield break;
            }
            try
            {
                DevConsole.Say("autostart: loading the save (MainMenuBook.LoadNewGame, as Continue does)");
                menu.LoadNewGame();
            }
            catch (Exception e) { DevConsole.Say("autostart: load failed, the title screen stays: " + e.Message); }
        }
    }
}
