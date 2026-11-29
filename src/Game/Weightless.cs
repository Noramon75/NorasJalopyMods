namespace NorasJalopyMods
{
    // Weightless items: goods, parts, crates, and other items (ObjectPickup) add nothing to the
    // car's boot and total weight, so a full car drives like an empty one. Only items: the car with
    // its installed parts (EngineComponent.weight, extras), the player, and the uncle keep their
    // weight (user, 2026-11-29). The items' physics mass stays as in the game, so throwing and
    // bumping feel the same; the user's fallback of 0.1 for physics is therefore not needed.
    public static class Weightless
    {
        static bool? on;

        // Replaces every read of ObjectPickup.rigidMass that adds to or subtracts from a weight
        // (boot and car weight when an item goes in or out or is loaded, the storage manual), not
        // the reads that set a rigidbody's mass. 0 rather than a small value: the game sums into
        // ints with truncation, so any fraction would make the car lighter by 1 with every item
        // taken out.
        public static float Weight(ObjectPickup pickup)
        {
            if (on == null) { on = Settings.On(ModKeys.WeightlessItems); }
            if (!on.Value) { return pickup.rigidMass; }
            Messages.Show(ModKeys.WeightlessItems, "Weightless items: " + pickup.name + " adds no weight");
            return 0f;
        }
    }
}
