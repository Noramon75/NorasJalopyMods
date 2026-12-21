using System.Collections.Generic;
using System.IO;
using System.Xml;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Fix: Motel sign in the wrong language (docs/game/motel.md). MotelLogic.SetMotelPrice, run when
    // Hub_CitySpawn builds a town, writes the two lines of the price sign (motelPriceText) in the
    // language of RouteGenerator.routeLevel, which is the town the leg started from: on the way out
    // the sign speaks the previous country's language, on the way home the next one's, and in
    // Dresden on the way out (level 0) it keeps the prefab's text. The town's own country is its
    // Hub_CitySpawn.countryHUBCode (1 Germany to 6 Turkey, the numbering of SetMotelPrice's
    // branches; the motel is part of the town, as BedLogic finds it through transform.root).
    //
    // The German sheet (DE_Inspector_UI) leaves every motel_price_* entry empty, so in German the
    // lines stay blank whatever country is chosen. The texts are the country's own words in every
    // language, so a line the current sheet leaves empty is taken from the English sheet. The
    // sign's font lacks some letters of these texts ("ć" of Dubrovnik's line); those are written
    // as their base letter.
    public static class FixMotelSign
    {
        const string Sheet = "Inspector_UI";
        // The English sheet's motel_price_* entries, read once when first needed.
        static Dictionary<string, string> english;

        static readonly ModSwitch on = new ModSwitch(ModKeys.MotelSignFix);
        static readonly string[] Countries = { "ger", "csfr", "hun", "yugo", "bul", "turk" };

        // The line of the current language, or the English one when the current sheet has none.
        static string Text(string key)
        {
            string text = Language.Get(key, Sheet);
            if (!string.IsNullOrEmpty(text) && !text.StartsWith("#!#")) { return text; }
            if (english == null) { english = ReadEnglish(); }
            string fallback;
            return english.TryGetValue(key, out fallback) ? fallback : text;
        }

        // The motel_price_* entries of Resources/Languages/EN_Inspector_UI, read like
        // Language.DoSwitch reads a sheet (XML entries, trimmed, unescaped).
        static Dictionary<string, string> ReadEnglish()
        {
            var entries = new Dictionary<string, string>();
            TextAsset asset = Resources.Load("Languages/EN_" + Sheet, typeof(TextAsset)) as TextAsset;
            if (asset == null) { Log(Level.Debug, "Fix: Motel sign in the wrong language: no English sheet"); return entries; }
            using (XmlReader reader = XmlReader.Create(new StringReader(asset.text)))
            {
                while (reader.ReadToFollowing("entry"))
                {
                    reader.MoveToFirstAttribute();
                    string key = reader.Value;
                    reader.MoveToElement();
                    string value = reader.ReadElementContentAsString().Trim().UnescapeXML();
                    if (key.StartsWith("motel_price_")) { entries[key] = value; }
                }
            }
            return entries;
        }

        // Postfix of MotelLogic.SetMotelPrice.
        public static void AfterMotelPrice(MotelLogic motel)
        {
            if (!on.On || motel == null || motel.motelPriceText == null || motel.motelPriceText.Length < 2) { return; }
            Hub_CitySpawn hub = motel.transform.root.GetComponent(typeof(Hub_CitySpawn)) as Hub_CitySpawn;
            if (hub == null || hub.countryHUBCode < 1 || hub.countryHUBCode > Countries.Length) { return; }
            string country = Countries[hub.countryHUBCode - 1];
            for (int i = 0; i < 2; i++)
            {
                TMPro.TextMeshPro line = motel.motelPriceText[i] == null ? null : motel.motelPriceText[i].GetComponent(typeof(TMPro.TextMeshPro)) as TMPro.TextMeshPro;
                if (line == null) { continue; }
                TMPro.TextMeshProFont font = line.font;
                Dictionary<int, TMPro.GlyphInfo> glyphs = font == null ? null : font.characterDictionary;
                string text = Text("motel_price_" + country + "_0" + (i + 1));
                line.text = glyphs == null ? text : FixMotelSignRules.Printable(text, c => glyphs.ContainsKey(c));
            }
            Log(Level.Debug, "Fix: Motel sign in the wrong language: " + country + " for " + hub.name);
        }
    }
}
