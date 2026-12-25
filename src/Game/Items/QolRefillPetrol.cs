using System;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Refill petrol from a loose tank (key RefillPetrol), docs/game/items.md. A click on the car's fuel
    // tank (EngineComponent with totalFuelAmount) with a loose one in the hand pours a litre over
    // (HandClick, HelperRefill). Pouring from a petrol can is the game's own.
    public static class QolRefillPetrol
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.RefillPetrol);
        static readonly string[] messages = { "PortableFuelActionNoOil", "PortableFuelActionLeanOil", "PortableFuelActionOptimalOil", "PortableFuelActionRichOil" };
        static PortableFuel anyCan;

        internal static bool On { get { return on.On; } }

        // The portion that pours from the held tank into the fitted one, or null when the two are no fuel tanks.
        internal static Func<bool> Pour(DragRigidbody hands, EngineComponent held, EngineComponent fitted)
        {
            if (!on.On || !Tank(held) || !Tank(fitted)) { return null; }
            return delegate { return Litre(hands, held, fitted); };
        }

        static bool Litre(DragRigidbody hands, EngineComponent held, EngineComponent fitted)
        {
            float before = fitted.currentFuelAmount;
            float litres = QolRefillPetrolRules.Portion(held.currentFuelAmount, fitted.totalFuelAmount - before);
            if (litres <= 0f) { return false; }
            int mix = Mathf.Clamp(held.fuelMix, 0, 3);
            // The tank's own way to take a litre from a can; it counts the mix and brings the car's
            // performance up to date. It always adds a whole litre.
            fitted.fuelLid.transform.parent.gameObject.SendMessage(messages[mix]);
            fitted.currentFuelAmount = Mathf.Min(before + litres, fitted.totalFuelAmount);
            held.currentFuelAmount = Mathf.Max(0f, held.currentFuelAmount - litres);
            hands.SetEngineCompUI1();
            HelperRefill.Play(hands.gameObject, PourSound());
            Log(Level.Debug, "refill petrol: " + litres.ToString("0.00") + " l, mix " + mix + ", from " + held.name + " to " + fitted.name);
            return true;
        }

        static bool Tank(EngineComponent part) { return part.totalFuelAmount > 0f && part.fuelLid != null; }

        // Tanks have no sound of their own: the one of any petrol can the game has loaded.
        static AudioClip PourSound()
        {
            if (anyCan == null)
            {
                UnityEngine.Object[] cans = Resources.FindObjectsOfTypeAll(typeof(PortableFuel));
                if (cans.Length > 0) { anyCan = (PortableFuel)cans[0]; }
            }
            return anyCan == null ? null : anyCan.pourAudio;
        }
    }
}
