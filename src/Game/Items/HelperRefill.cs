using System;
using UnityEngine;

namespace NorasJalopyMods
{
    // Pouring from a loose tank in the hand into the car's tank, shared by Refill petrol and Refill
    // water: one portion at the click and one more every HelperRefill.Seconds while the button is held.
    internal static class HelperRefill
    {
        internal const float Seconds = 0.6f;

        // True when a portion was poured, so the click is used up; otherwise it stays the game's.
        internal static bool Click(DragRigidbody hands, GameObject clicked)
        {
            EngineComponent held = Part(hands.isHolding1), fitted = Part(clicked);
            // The tank's filler and lid are children of the tank with a collider of their own.
            if (fitted == null && clicked.transform.parent != null) { fitted = Part(clicked.transform.parent.gameObject); }
            if (held == null || fitted == null || !Pickup(fitted).isInEngine || !Pickup(held).isPurchased) { return false; }
            Func<bool> pour = QolRefillPetrol.Pour(hands, held, fitted) ?? QolRefillWater.Pour(hands, held, fitted);
            if (pour == null || !pour()) { return false; }
            var going = hands.GetComponent(typeof(RefillPouring)) as RefillPouring ?? (RefillPouring)hands.gameObject.AddComponent(typeof(RefillPouring));
            going.Begin(hands, held.gameObject, fitted.gameObject, pour);
            return true;
        }

        static EngineComponent Part(GameObject item)
        {
            EngineComponent part = item.GetComponent(typeof(EngineComponent)) as EngineComponent;
            return part != null && Pickup(part) != null ? part : null;
        }

        static ObjectPickup Pickup(EngineComponent part) { return part.GetComponent(typeof(ObjectPickup)) as ObjectPickup; }

        internal static void Play(GameObject at, AudioClip clip)
        {
            if (clip != null) { AudioSource.PlayClipAtPoint(clip, at.transform.position); }
        }
    }

    // Repeats the portion while the click is held and both tanks stay where they are.
    public class RefillPouring : MonoBehaviour
    {
        DragRigidbody hands;
        mainMenu menu;
        GameObject held;
        GameObject fitted;
        Func<bool> pour;
        float next;

        internal void Begin(DragRigidbody by, GameObject from, GameObject to, Func<bool> portion)
        {
            hands = by;
            menu = by.GetComponent(typeof(mainMenu)) as mainMenu;
            held = from;
            fitted = to;
            pour = portion;
            next = Time.time + HelperRefill.Seconds;
            enabled = true;
        }

        void Update()
        {
            if (pour == null) { enabled = false; return; }
            if (Time.time < next) { return; }
            next = Time.time + HelperRefill.Seconds;
            if (Pressed() && held != null && fitted != null && hands.isHolding1 == held && !PlayerHands.Holds(hands, fitted)
                && (fitted.transform.position - hands.transform.position).magnitude <= hands.maxRayDistance * 1.5f && pour()) { return; }
            pour = null;
            enabled = false;
        }

        // The same three inputs as the game's click.
        bool Pressed()
        {
            return Input.GetButton("Fire1") || menu != null && (Input.GetKey(menu.assignedInputStrings[16]) || Input.GetKey(menu.assignedInputStrings[17]));
        }
    }
}
