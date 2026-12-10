using System.Collections.Generic;

namespace NorasJalopyMods
{
    // The F7 shortcut of the debug console (DevConsole): the file shortcut.txt in the debug folder (%APPDATA%\NorasJalopyMods\debug)
    // holds one command per line, run in order as if appended to commands.txt; empty lines and lines
    // starting with # are skipped. Linked into the tests; no Unity calls.
    internal static class DevShortcutRules
    {
        internal const string FileName = "shortcut.txt";
        internal const string Undefined = "<no shortcut defined>";

        internal static List<string> Commands(string text)
        {
            var commands = new List<string>();
            if (text == null) { return commands; }
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim();
                // A UTF-8 byte order mark that the reader left in front of the first line.
                line = line.TrimStart('﻿').Trim();
                if (line.Length == 0 || line[0] == '#') { continue; }
                commands.Add(line);
            }
            return commands;
        }
    }
}
