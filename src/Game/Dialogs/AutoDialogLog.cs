using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Dialogue log (no switch, no mods.ini key, so it does not count as an active mod): every line a
    // character says goes to the log as "dialog: message id: <keys>; values: [<values>]", at Debug
    // level (with "Debug messages & logs"); the debug console build writes it to its output too.
    // All speech of the game (Scene1_Logic, UncleLogic, MotelLogic, doorKnocking, BorderLogic, Shop,
    // LaikaBuilding) sets DialogueStuffs.word to the finished line and calls StartTypeText, which
    // types it into the speech bubble. The lines are built from the game's texts (Language.Get(key,
    // sheet)) joined with numbers and names, e.g. the border's "<ba_gen_journ_13> 2
    // <ba_gen_journ_29>". The keys are found back by searching the current language's texts in
    // the line, longest first; what no text covers are the values.
    public static class AutoDialogLog
    {
        // Texts shorter than this are not searched: single words and signs would match inside others.
        const int MinText = 3;
        static readonly Regex Markup = new Regex(@"\[/?[a-z0-9-]*\]", RegexOptions.IgnoreCase);
        static object indexedSheets;
        static List<Text> texts;

        // Classes, not KeyValuePair or other value-type generics: the Unity 4.5 Mono JIT compiles
        // those late, which can crash the game (FixPreCompile).
        sealed class Text
        {
            internal string Key;
            internal string Value;
        }

        sealed class Found
        {
            internal int At;
            internal string Key;
        }

        // Prefix of DialogueStuffs.StartTypeText.
        public static void Line(DialogueStuffs dialogue)
        {
            try
            {
#if DEV_CONSOLE
                bool console = true;
#else
                bool console = false;
#endif
                if (dialogue == null || (!console && !On(Level.Debug))) { return; }
                string text = Describe(dialogue.word ?? "");
#if DEV_CONSOLE
                DevConsole.Say(text);
                DevAwait.Heard(text);
#else
                Log(Level.Debug, text);
#endif
            }
            catch (Exception e) { Log(Level.Error, "dialog log failed: " + e.Message); }
        }

        internal static string Describe(string line)
        {
            var ids = new List<Found>();
            bool[] used = new bool[line.Length];
            foreach (Text entry in Texts())
            {
                int at = FreeIndexOf(line, entry.Value, used);
                if (at < 0) { continue; }
                for (int i = at; i < at + entry.Value.Length; i++) { used[i] = true; }
                ids.Add(new Found { At = at, Key = entry.Key });
            }
            ids.Sort(ByPlace);
            var values = new List<string>();
            var run = new StringBuilder();
            for (int i = 0; i <= line.Length; i++)
            {
                if (i < line.Length && !used[i]) { run.Append(line[i]); continue; }
                // Without NGUI's markup ([b]40[/b] for a bold number).
                string v = Markup.Replace(run.ToString(), "").Trim();
                if (HasWordOrDigit(v)) { values.Add(v); }
                run.Length = 0;
            }
            var sb = new StringBuilder("dialog: message id: ");
            if (ids.Count == 0) { sb.Append('-'); }
            for (int i = 0; i < ids.Count; i++) { sb.Append(i > 0 ? ", " : "").Append(ids[i].Key); }
            sb.Append("; values: [").Append(string.Join(", ", values.ToArray())).Append(']');
            return sb.ToString();
        }

        static int ByPlace(Found a, Found b) => a.At.CompareTo(b.At);

        static int ByLength(Text a, Text b) => b.Value.Length.CompareTo(a.Value.Length);

        // The first place of text in line that no earlier (longer) text took.
        static int FreeIndexOf(string line, string text, bool[] used)
        {
            for (int at = line.IndexOf(text, StringComparison.Ordinal); at >= 0; at = line.IndexOf(text, at + 1, StringComparison.Ordinal))
            {
                bool free = true;
                for (int i = at; i < at + text.Length && free; i++) { free = !used[i]; }
                if (free) { return at; }
            }
            return -1;
        }

        static bool HasWordOrDigit(string v)
        {
            foreach (char c in v) { if (char.IsLetterOrDigit(c)) { return true; } }
            return false;
        }

        // The current language's texts of all sheets (Language.currentEntrySheets, private: sheet
        // title to key to text), longest first; rebuilt when the language switches (a new table).
        // The dictionaries are read through copies of their key and value collections, not with
        // foreach, whose enumerators are value types.
        static List<Text> Texts()
        {
            FieldInfo field = typeof(Language).GetField("currentEntrySheets", BindingFlags.NonPublic | BindingFlags.Static);
            var sheets = field == null ? null : field.GetValue(null) as Dictionary<string, Dictionary<string, string>>;
            if (sheets == null) { return new List<Text>(); }
            if (ReferenceEquals(sheets, indexedSheets) && texts != null) { return texts; }
            var list = new List<Text>();
            var sheetList = new List<Dictionary<string, string>>(sheets.Values);
            for (int s = 0; s < sheetList.Count; s++)
            {
                var sheet = sheetList[s];
                var keys = new List<string>(sheet.Keys);
                for (int k = 0; k < keys.Count; k++)
                {
                    string value = sheet[keys[k]];
                    if (value != null && value.Trim().Length >= MinText) { list.Add(new Text { Key = keys[k], Value = value }); }
                }
            }
            list.Sort(ByLength);
            indexedSheets = sheets;
            texts = list;
            return list;
        }
    }
}
