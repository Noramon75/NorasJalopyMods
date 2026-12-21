using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Xml;
using TMPro;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Newspaper in every language (QoL > Motel), docs/game/motel.md. Newspaper.Start destroys the
    // motel's newspaper unless the language is English, although every headline (nws_*, sheet
    // Inspector_UI) is translated. The mod keeps it. The headlines' font size and character
    // spacing (Newspaper.fontSize, characterSpacing) are tuned for the English texts, so after a
    // headline is set it is measured against the English text of the same key at the same size
    // and made smaller until it takes no more room (this TextMeshPro has no auto-sizing).
    public static class QolNewspaperLanguages
    {
        const string Sheet = "Inspector_UI";

        static readonly ModSwitch on = new ModSwitch(ModKeys.NewspaperLanguages);

        // The room a headline may take, as a factor on the English headline's size. Adjusted by
        // trial: the debug console's "world newspaper" sets it for the running game.
        internal static float Slack = 1f;

        // The English headlines (nws_*), read once when first needed.
        static Dictionary<string, string> english;

        // The key of the headline set last (see Headline).
        static string lastKey;

        // Replaces UnityEngine.Object.Destroy(gameObject) in the Newspaper.Start coroutine, which
        // runs only when the language is not English.
        public static void Keep(UnityEngine.Object paper)
        {
            // Hard mode needs the newspaper in every language: it tells the banned goods (BigHardMode.AttachNewspaper).
            if (!on.On && !BigHardMode.On) { UnityEngine.Object.Destroy(paper); return; }
            Log(Level.Debug, "Newspaper in every language: kept in " + Language.CurrentLanguage());
        }

        // Replaces Language.Get(key, sheet) in the headline methods of Newspaper: remembers the key
        // for Fit.
        public static string Headline(string key, string sheet)
        {
            lastKey = key;
            return Language.Get(key, sheet);
        }

        // Postfix of the Newspaper.EconomyState* methods, which set the headline's text, size, and
        // spacing: makes a translated headline fit.
        public static void Fit(Newspaper paper)
        {
            if (!on.On || (object)paper == null || lastKey == null || Language.CurrentLanguage() == LanguageCode.EN) { return; }
            try { Refit(paper); }
            catch (Exception e) { Log(Level.Warn, "Newspaper in every language: " + e.Message); }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Refit(Newspaper paper)
        {
            TextMeshPro title = paper.title == null ? null : paper.title.GetComponent(typeof(TextMeshPro)) as TextMeshPro;
            if (title == null) { return; }
            string translated = title.text;
            string reference = EnglishText(lastKey);
            if (reference == null) { return; }
            float baseSize = title.fontSize;
            // The English headline at the game's size is the box.
            title.text = reference;
            title.ForceMeshUpdate();
            Vector3 box = title.bounds.size;
            title.text = Printable(title, translated);
            title.ForceMeshUpdate();
            float size = baseSize;
            for (int step = 0; step < QolNewspaperLanguagesRules.MaxSteps; step++)
            {
                Vector3 now = title.bounds.size;
                float next = QolNewspaperLanguagesRules.NextSize(size, baseSize, now.x, now.y, box.x, box.y, Slack);
                if (next >= size) { break; }
                size = next;
                title.fontSize = size;
                title.ForceMeshUpdate();
            }
            Log(Level.Debug, "Newspaper in every language: " + lastKey + " font " + baseSize + " -> " + size);
        }

        // The text with the letters the title's font lacks replaced by their base letters, as the
        // motel sign does (Fix: Motel sign in the wrong language).
        static string Printable(TextMeshPro title, string text)
        {
            TextMeshProFont font = title.font;
            Dictionary<int, GlyphInfo> glyphs = font == null ? null : font.characterDictionary;
            return glyphs == null ? text : FixMotelSignRules.Printable(text, c => glyphs.ContainsKey(c));
        }

        // The English text of a headline key, or null.
        static string EnglishText(string key)
        {
            if (english == null) { english = ReadEnglish(); }
            string text;
            return english.TryGetValue(key, out text) ? text : null;
        }

        // The nws_* entries of Resources/Languages/EN_Inspector_UI, read like Language.DoSwitch
        // reads a sheet (XML entries, trimmed, unescaped).
        static Dictionary<string, string> ReadEnglish()
        {
            var entries = new Dictionary<string, string>();
            TextAsset asset = Resources.Load("Languages/EN_" + Sheet, typeof(TextAsset)) as TextAsset;
            if (asset == null) { Log(Level.Debug, "Newspaper in every language: no English sheet"); return entries; }
            using (XmlReader reader = XmlReader.Create(new StringReader(asset.text)))
            {
                while (reader.ReadToFollowing("entry"))
                {
                    reader.MoveToFirstAttribute();
                    string key = reader.Value;
                    reader.MoveToElement();
                    string value = reader.ReadElementContentAsString().Trim().UnescapeXML();
                    if (key.StartsWith("nws_")) { entries[key] = value; }
                }
            }
            return entries;
        }
    }
}
