using System;
using System.Collections.Generic;

namespace NorasJalopyMods
{
    // Rules of Language selected automatically (docs/game/game.md), shared by the catalog, the game
    // side, and the tests.
    internal static class QolAutoLanguageRules
    {
        internal const string Game = "game";
        internal const string Last = "last";

        // The languages with a flag on the page: the game's LanguageCode and the name in the list,
        // alphabetical. The names are English, since the menus' fonts do not have every script.
        internal static readonly string[][] Languages =
        {
            new[] { "ZH", "Chinese" }, new[] { "HR", "Croatian" }, new[] { "NL", "Dutch" }, new[] { "EN", "English" },
            new[] { "FI", "Finnish" }, new[] { "FR", "French" }, new[] { "DE", "German" }, new[] { "HU", "Hungarian" },
            new[] { "IT", "Italian" }, new[] { "JA", "Japanese" }, new[] { "KO", "Korean" }, new[] { "NO", "Norwegian" },
            new[] { "PL", "Polish" }, new[] { "PT_BR", "Portuguese (Brazil)" }, new[] { "RO", "Romanian" }, new[] { "RU", "Russian" },
            new[] { "SK", "Slovak" }, new[] { "ES", "Spanish" }, new[] { "TR", "Turkish" },
        };

        internal static List<ModOption> Options()
        {
            var options = new List<ModOption> { new ModOption(Game, "game"), new ModOption(Last, "last used") };
            foreach (string[] language in Languages) { options.Add(new ModOption(language[0].ToLowerInvariant(), language[1])); }
            return options;
        }

        // The language code to start with, or null when the game asks: the mod is off, its value is
        // unknown, or it is the last language and none was ever chosen.
        internal static string Code(string value, string lastUsed)
        {
            if (string.IsNullOrEmpty(value)) { return null; }
            if (string.Equals(value, Last, StringComparison.OrdinalIgnoreCase)) { return string.IsNullOrEmpty(lastUsed) ? null : lastUsed; }
            foreach (string[] language in Languages)
            {
                if (string.Equals(language[0], value, StringComparison.OrdinalIgnoreCase)) { return language[0]; }
            }
            return null;
        }
    }
}
