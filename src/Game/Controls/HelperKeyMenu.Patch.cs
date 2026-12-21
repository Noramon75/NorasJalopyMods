using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of HelperKeyMenu: patch sites (game side: Controls/HelperKeyMenu.cs).
    internal static class HelperKeyMenuPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["KeyMenu.Opened"] = 2,
            ["KeyMenu.Save"] = 2,
            ["KeyMenu.Discard"] = 2,
            ["KeyMenu.Reset"] = 2,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            counts["KeyMenu.Opened"] = Postfix(module, "MainMenuBook", "OpenOptionsKeyInput", refs.Get("HelperKeyMenu", "OpenedTitle"))
                + Postfix(module, "mainMenu", "OpenOptionsSetKeyBindings", refs.Get("HelperKeyMenu", "OpenedPause"));
            counts["KeyMenu.Save"] = Prefix(module, "MainMenuBook", "SaveKeyBindings", refs.Get("HelperKeyMenu", "SaveTitle"))
                + Prefix(module, "mainMenu", "SaveKeyBindings", refs.Get("HelperKeyMenu", "SavePause"));
            counts["KeyMenu.Discard"] = Prefix(module, "MainMenuBook", "ResetKeyBindingsToPrevSetting", refs.Get("HelperKeyMenu", "DiscardTitle"))
                + Prefix(module, "mainMenu", "ResetKeyBindingsToPrevSetting", refs.Get("HelperKeyMenu", "DiscardPause"));
            counts["KeyMenu.Reset"] = SkipPrefix(module, "MainMenuBook", "ResetKeyInputToDefault", refs.Get("HelperKeyMenu", "ResetTitle"))
                + SkipPrefix(module, "mainMenu", "ResetKeyInputToDefault", refs.Get("HelperKeyMenu", "ResetPause"));
        }

        // Key bindings extended pages on the game's key binding page, title menu (MainMenuBook) and pause
        // menu (mainMenu): postfix on the open methods, prefix on SaveKeyBindings (Accept) and
        // ResetKeyBindingsToPrevSetting (Back), "if (HelperKeyMenu.Reset*(this)) return;" in front of
        // ResetKeyInputToDefault (Reset to default on the mod's pages resets only the mod's keys).
    }
}
