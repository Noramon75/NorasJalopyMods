using System.Collections.Generic;
using Mono.Cecil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of FixUncleStory: patch sites (game side: Uncle/FixUncleStory.cs).
    internal static class FixUncleStoryPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["UncleStoryFix"] = 9,
        };

        // Postfixes (this passed) on Scene1_Logic.Start, mainMenu.SaveData, MotelLogic.WakeUpInTown,
        // HomeLogic.GateClose, MotelLogic.CarEnter, and MainMenuClickers.EraseSaveData; a
        // prefix (this passed) on mainMenu.SaveAndReturnHome; a skip prefix on
        // BedLogic.UncleReadyForNextDay (patched before Fix: Uncle stuck after a crash, whose prefix
        // then runs first); a prefix returning null on the coroutine starter UncleLogic.CarStoppedAtMotel.
        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["UncleStoryFix"] =
                Postfix(module, "Scene1_Logic", "Start", refs.Get("FixUncleStory", "Loaded"))
                + Postfix(FindMethodByName(module, "mainMenu", "SaveData"), refs.Get("FixUncleStory", "Saved"))
                + Postfix(module, "MotelLogic", "WakeUpInTown", refs.Get("FixUncleStory", "WokeInTown"))
                + Postfix(module, "HomeLogic", "GateClose", refs.Get("FixUncleStory", "Home"))
                + Postfix(module, "MotelLogic", "CarEnter", refs.Get("FixUncleStory", "CarAtMotel"))
                + Postfix(module, "MainMenuClickers", "EraseSaveData", refs.Get("FixUncleStory", "Erase"))
                + Prefix(module, "mainMenu", "SaveAndReturnHome", refs.Get("FixUncleStory", "ReturnsHome"))
                + SkipPrefix(module, "BedLogic", "UncleReadyForNextDay", refs.Get("FixUncleStory", "Morning"))
                + SkipPrefixEnumerator(module, "UncleLogic", "CarStoppedAtMotel", refs.Get("FixUncleStory", "Arrived"));
        }
    }
}
