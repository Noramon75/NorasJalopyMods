using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Fix: Goods falling behind the shop counter (key ShopCounterFix). At the market's till the
    // goods of a trade fly onto the counter and lie there as loose rigidbodies (Shop.PlaceObjectInto-
    // ShoppingBag*, a path ending above the counter top); the counter is open towards the shop lady,
    // so goods that roll or are pushed off its back edge fall behind it, where the player cannot go
    // (docs/game/shops.md). With the fix an invisible wall stands along that edge.
    //
    // Every market prefab (one per country) holds the same counter, HUB_Market/Cube_1111, turned
    // with the building. The wall is built in the counter's own frame from its mesh bounds: the
    // local axis nearest to world up gives the top, the horizontal axis towards the shop lady
    // (Shop.shopCharacter) the back edge, and the third axis the length.
    public static class FixShopCounter
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.ShopCounterFix);
        internal const string WallName = "NorasJalopyMods.CounterWall";
        const string CounterPath = "HUB_Market/Cube_1111";
        // In world units: above the counter top (tall goods such as tyres stay behind it too) and thick.
        const float Height = 1.5f;
        const float Thickness = 0.1f;

        // Prefix of Shop.Start (the factory of its coroutine: runs once when the market starts).
        public static void Build(Shop shop)
        {
            if (!on.On || shop == null || shop.transform.parent == null) { return; }
            Transform counter = shop.transform.parent.Find(CounterPath);
            var filter = counter != null ? counter.GetComponent(typeof(MeshFilter)) as MeshFilter : null;
            if (filter == null || filter.sharedMesh == null || shop.shopCharacter == null)
            {
                Log(Level.Warn, "Shop counter: no counter or shop lady in " + shop.transform.parent.name + "; no wall");
                return;
            }
            if (counter.Find(WallName) != null) { return; }
            Bounds b = filter.sharedMesh.bounds;
            int up = Largest(counter.InverseTransformDirection(Vector3.up), -1);
            Vector3 toLady = counter.InverseTransformPoint(shop.shopCharacter.transform.position) - b.center;
            int back = Largest(toLady, up);
            int along = 3 - up - back;
            Vector3 scale = counter.lossyScale;
            float upSign = Mathf.Sign(counter.InverseTransformDirection(Vector3.up)[up]);
            float backSign = Mathf.Sign(toLady[back]);
            float height = Height / Mathf.Abs(scale[up]);
            float thickness = Thickness / Mathf.Abs(scale[back]);

            Vector3 center = b.center;
            center[up] = b.center[up] + upSign * (b.extents[up] + height / 2f);
            center[back] = b.center[back] + backSign * (b.extents[back] - thickness / 2f);
            Vector3 size = Vector3.zero;
            size[up] = height;
            size[back] = thickness;
            size[along] = b.size[along];

            // On the counter's layer, so that it stops whatever the counter stops; no renderer.
            var wall = new GameObject(WallName);
            wall.layer = counter.gameObject.layer;
            wall.transform.parent = counter;
            wall.transform.localPosition = Vector3.zero;
            wall.transform.localRotation = Quaternion.identity;
            wall.transform.localScale = Vector3.one;
            var box = (BoxCollider)wall.AddComponent(typeof(BoxCollider));
            box.center = center;
            box.size = size;
            Log(Level.Info, "Shop counter: wall behind the counter of " + shop.transform.parent.name + " at " + wall.transform.TransformPoint(center));
        }

        // Index of the component with the largest magnitude, skipping one index (-1: none).
        static int Largest(Vector3 v, int skip)
        {
            int best = -1;
            for (int i = 0; i < 3; i++)
            {
                if (i == skip) { continue; }
                if (best < 0 || Mathf.Abs(v[i]) > Mathf.Abs(v[best])) { best = i; }
            }
            return best;
        }
    }
}
