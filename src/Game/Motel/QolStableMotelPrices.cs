using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Stable motel prices per town (docs/game/motel.md). MotelLogic.SetMotelPrice, run once when
    // Hub_CitySpawn builds a town, adds 5 per RouteGenerator.routeLevel above 1 to roomPrice. That
    // level is the town the leg started from, so the price follows the previous town, and after
    // Istanbul (level 6) the motels on the way home are dearer than Istanbul's. A prefix changes
    // roomPrice by the difference to the way-out surcharge of the town's own country
    // (Hub_CitySpawn.countryHUBCode of the motel's root), so after the game's addition the price is
    // the town's. Being a prefix, it comes before Hard mode's postfix, which raises the result.
    public static class QolStableMotelPrices
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.StableMotelPrices);

        // Prefix of MotelLogic.SetMotelPrice.
        public static void BeforeMotelPrice(MotelLogic motel)
        {
            if (!on.On || motel == null) { return; }
            RouteGenerator route = Scene.Route();
            Hub_CitySpawn hub = motel.transform.root.GetComponent(typeof(Hub_CitySpawn)) as Hub_CitySpawn;
            if (route == null || hub == null) { return; }
            int level = route.routeLevel;
            int correction = QolStableMotelPricesRules.Correction(level, hub.countryHUBCode);
            if (correction == 0) { return; }
            motel.roomPrice += correction;
            // The game writes the sign only at levels 2 to 6; at 0 and 1 it keeps the prefab's
            // price, so the sign gets the price the room will have.
            int price = motel.roomPrice + QolStableMotelPricesRules.GameSurcharge(level);
            TMPro.TextMeshPro sign = motel.motelPrice == null ? null : motel.motelPrice.GetComponent(typeof(TMPro.TextMeshPro)) as TMPro.TextMeshPro;
            if (sign != null) { sign.text = price.ToString(); }
            Log(Level.Debug, "Stable motel prices per town: room " + price + " in " + hub.name + " instead of " + (price - correction));
        }
    }
}
