using System;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Refill water from a loose tank (key RefillWater), docs/game/items.md. A click on the car's water
    // tank (EngineComponent with totalWaterCharges) with a loose one in the hand pours a third of a
    // bottle over (HandClick, HelperRefill). Pouring from a water bottle is the game's own.
    public static class QolRefillWater
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.RefillWater);
        static WaterBottleLogic anyBottle;

        internal static bool On { get { return on.On; } }

        // The portion that pours from the held tank into the fitted one, or null when the two are no water tanks.
        internal static Func<bool> Pour(DragRigidbody hands, EngineComponent held, EngineComponent fitted)
        {
            if (!on.On || !Tank(held) || !Tank(fitted)) { return null; }
            return delegate { return Portion(hands, held, fitted); };
        }

        static bool Portion(DragRigidbody hands, EngineComponent held, EngineComponent fitted)
        {
            int before = fitted.currentWaterCharges;
            int units = QolRefillWaterRules.Portion(held.currentWaterCharges, fitted.totalWaterCharges - before);
            if (units <= 0) { return false; }
            // The tank's own way to take water from a bottle: it opens the lid and brings the
            // dashboard's warning up to date. It always adds four units.
            WaterSupplyRelay relay = Relay(fitted);
            relay.gameObject.SetActive(true);
            fitted.Action();
            fitted.currentWaterCharges = before + units;
            relay.WaterUpdate();
            held.currentWaterCharges -= units;
            Relay(held).WaterUpdate();
            hands.SetEngineCompUI1();
            HelperRefill.Play(hands.gameObject, PourSound());
            Log(Level.Debug, "refill water: " + units + " units from " + held.name + " to " + fitted.name);
            return true;
        }

        static bool Tank(EngineComponent part) { return part.totalWaterCharges > 0 && Relay(part) != null; }

        // The relay is the tank's first child, which can be inactive.
        static WaterSupplyRelay Relay(EngineComponent tank)
        {
            return tank.transform.childCount == 0 ? null : tank.transform.GetChild(0).GetComponent(typeof(WaterSupplyRelay)) as WaterSupplyRelay;
        }

        // Tanks have no sound of their own: the one of any water bottle the game has loaded.
        static AudioClip PourSound()
        {
            if (anyBottle == null)
            {
                UnityEngine.Object[] bottles = Resources.FindObjectsOfTypeAll(typeof(WaterBottleLogic));
                if (bottles.Length > 0) { anyBottle = (WaterBottleLogic)bottles[0]; }
            }
            return anyBottle == null ? null : anyBottle.pourAudio;
        }
    }
}
