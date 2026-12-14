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
    public static class FixMotelSign
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.MotelSignFix);
        static readonly string[] Countries = { "ger", "csfr", "hun", "yugo", "bul", "turk" };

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
                if (line != null) { line.text = Language.Get("motel_price_" + country + "_0" + (i + 1), "Inspector_UI"); }
            }
            Log(Level.Debug, "Fix: Motel sign in the wrong language: " + country + " for " + hub.name);
        }
    }
}
