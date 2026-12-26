using UnityEngine;

namespace NorasJalopyMods
{
    // The player's click with something in the hand (DragRigidbody.Update): the raycast the game does
    // at the click goes through Raycast, so a mod can take the click before the game acts on it.
    // Refill petrol and Refill water pour from the tank in the hand into the one in the car.
    public static class HandClick
    {
        // Replaces "Physics.Raycast(ray, out hit, distance, mask)" of the click. False ends the game's
        // click, as when nothing is hit.
        public static bool Raycast(Ray ray, out RaycastHit hit, float distance, int mask)
        {
            if (!Physics.Raycast(ray, out hit, distance, mask)) { return false; }
            if (!QolRefillPetrol.On && !QolRefillWater.On) { return true; }
            DragRigidbody hands = PlayerHands.Get();
            if (hands == null || hands.isHolding1 == null || hands.pickingUp || hit.collider == null) { return true; }
            return !HelperRefill.Click(hands, hit.collider.gameObject);
        }
    }
}
