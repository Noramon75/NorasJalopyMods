namespace NorasJalopyMods
{
    // The geometry of Home storage fills from the back (docs/game/home.md), engine-free for the tests.
    internal static class QolStorageFromBackRules
    {
        // A shelf (the prefab ShelfInventory, local axes: x its depth, y its length, z up) holds two
        // boxes along y, around y -0.1 and 2.3, with the tyres between them.
        internal const float BetweenBoxes = 1.1f;

        internal static int Box(float y) => y < BetweenBoxes ? 0 : 1;

        // The middle of the places of one box, about which it is turned: halfway between the outermost.
        internal static float Middle(float min, float max) => (min + max) / 2f;
    }
}
