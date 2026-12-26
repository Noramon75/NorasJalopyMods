namespace NorasJalopyMods
{
    // Pure rules of Border search includes the ground (docs/game/border.md), engine-free so the app-side
    // tests can check them: what the guard does with one item he finds around the post.
    internal static class BigBorderGroundSearchRules
    {
        public enum Find { Ignore, Banned, Stolen }

        // The facts of one ObjectPickup as the search sees them.
        public struct Item
        {
            public string Name;
            public int ObjectID;
            // Lying free in the world (no parent), in the player's hands, or in a basket that is.
            public bool Free;
            public bool InBox;
            // Lying there already when the post was first seen (scenery of the post).
            public bool Baseline;
            public bool InEngine, InGateLock, BeingRemoved;
            public bool TradeGood;
            // The trade good is banned at this post (CheatNoIllegalGoods.IsBanned).
            public bool Banned;
            // Paid, as the car search reads it (CheatIgnoreStolenGoods.Purchased).
            public bool Purchased;
        }

        // The car key, the passport, and the wallet (objectID 0 and these names), which the game
        // never treats as goods.
        public static bool IsPersonal(string name, int objectID)
        {
            return objectID == 0 && (name == "CarKey" || name == "PassportStuff" || name == "Wallet");
        }

        // The car search's own test (BorderLogic.PerformBootSearch, single slots): a trade good
        // banned at the post, or an unpaid item that is not a trade good; only for free items in
        // the radius that are not the post's scenery, the player's papers, or a part fitted
        // somewhere.
        public static Find Classify(Item item)
        {
            if (!item.Free || !item.InBox || item.Baseline) { return Find.Ignore; }
            if (item.InEngine || item.InGateLock || item.BeingRemoved || IsPersonal(item.Name, item.ObjectID)) { return Find.Ignore; }
            if (item.TradeGood) { return item.Banned ? Find.Banned : Find.Ignore; }
            return item.Purchased ? Find.Ignore : Find.Stolen;
        }

        // Inside the search box: a square aligned with the gate, centred on the post, reaching
        // half from it in every direction horizontally and halfHeight up and down. (dx, dy, dz) is
        // the item's offset from the post, (nx, nz) the gate's driving direction.
        public static bool InSearchBox(float dx, float dy, float dz, float nx, float nz, float half, float halfHeight)
        {
            float along = dx * nx + dz * nz;
            float side = dz * nx - dx * nz;
            return System.Math.Abs(along) <= half && System.Math.Abs(side) <= half && System.Math.Abs(dy) <= halfHeight;
        }
    }
}
