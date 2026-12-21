using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace NorasJalopyMods
{
    // Debug console: the gates (ShopGate) and the crate test commands. "world gates" lists the
    // gates, "world gate <n> open|close|hit" moves one the way its owner does or drops a ball on
    // it, "route crate <n> empty|open" makes a crate of "route crates" empty as if spawned so and
    // opens it as holding the mouse button does. The handlers get the words from the action on
    // (a[0] is "gate" or "crate").
    internal static class DevGates
    {
        sealed class Found
        {
            internal ShopGate Script;
            internal string Owner;
            internal MonoBehaviour OwnerScript;
        }

        static List<Found> List()
        {
            var list = new List<Found>();
            foreach (Object o in Object.FindObjectsOfType(typeof(ShopGate)))
            {
                var g = new Found { Script = (ShopGate)o, Owner = "none" };
                GameObject go = g.Script.gameObject;
                foreach (Object s in Object.FindObjectsOfType(typeof(Store))) { if (((Store)s).gateObj == go) { g.Owner = "Store"; g.OwnerScript = (Store)s; } }
                foreach (Object s in Object.FindObjectsOfType(typeof(Hub_CitySpawn))) { if (((Hub_CitySpawn)s).gateObj == go) { g.Owner = "Hub_CitySpawn"; g.OwnerScript = (Hub_CitySpawn)s; } }
                foreach (Object s in Object.FindObjectsOfType(typeof(HomeLogic))) { if (((HomeLogic)s).gateObj == go) { g.Owner = "HomeLogic"; g.OwnerScript = (HomeLogic)s; } }
                foreach (Object s in Object.FindObjectsOfType(typeof(ScrapYard))) { if (((ScrapYard)s).gateObj == go) { g.Owner = "ScrapYard"; g.OwnerScript = (ScrapYard)s; } }
                list.Add(g);
            }
            Vector3 from = DevWorld.PlayerPosition();
            list.Sort((x, y) => (x.Script.transform.position - from).sqrMagnitude.CompareTo((y.Script.transform.position - from).sqrMagnitude));
            return list;
        }

        internal static string Gates()
        {
            var list = List();
            var sb = new StringBuilder(list.Count + " gates (ShopGate), nearest first");
            for (int i = 0; i < list.Count && i < 15; i++)
            {
                Found g = list[i];
                Transform t = g.Script.transform;
                Collider col = t.collider;
                sb.Append('\n').Append(i + 1).Append(' ').Append(t.parent != null ? t.parent.name + "/" : "").Append(t.name)
                    .Append(" at ").Append(DevCommands.At(t.position)).Append(" local ").Append(t.localPosition)
                    .Append(", owner ").Append(g.Owner);
                Store store = g.OwnerScript as Store;
                if (store != null) { sb.Append(store.gateClosed ? " (closed or closing)" : " (open or opening)").Append(store.marketGate ? ", market gate" : ""); }
                sb.Append(", tweens ").Append(iTween.Count(t.gameObject))
                    .Append(", collider ").Append(col == null ? "none" : col.GetType().Name + (col.isTrigger ? " trigger" : ""))
                    .Append(", rigidbody ").Append(t.rigidbody == null ? "none" : t.rigidbody.isKinematic ? "kinematic" : "dynamic");
            }
            return sb.ToString();
        }

        internal static string Gate(string[] a)
        {
            var list = List();
            int n;
            if (a.Length < 3 || !int.TryParse(a[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) { return DevHelp.Usage("world gate"); }
            if (n < 1 || n > list.Count) { return list.Count == 0 ? "no gates in the scene" : "gate 1.." + list.Count; }
            Found g = list[n - 1];
            string what = a[2].ToLowerInvariant();
            Store store = g.OwnerScript as Store;
            Hub_CitySpawn hub = g.OwnerScript as Hub_CitySpawn;
            HomeLogic home = g.OwnerScript as HomeLogic;
            switch (what)
            {
                case "open":
                    // A shop gate opens only from the closed state (Store.GateOpen tests gateClosed).
                    if (store != null) { if (!store.gateClosed) { store.GateClose(); } store.GateOpen(); return "gate " + n + ": Store.GateOpen, tweens " + iTween.Count(g.Script.gameObject); }
                    if (hub != null) { hub.GateOpen(); return "gate " + n + ": Hub_CitySpawn.GateOpen, tweens " + iTween.Count(g.Script.gameObject); }
                    if (home != null) { home.ReturningHomeReadyUp(); return "gate " + n + ": HomeLogic.ReturningHomeReadyUp, tweens " + iTween.Count(g.Script.gameObject); }
                    return "gate " + n + ": owner " + g.Owner + " cannot be opened from here";
                case "close":
                    if (store != null) { store.GateClose(); return "gate " + n + ": Store.GateClose, tweens " + iTween.Count(g.Script.gameObject); }
                    if (hub != null) { hub.GateClose(); return "gate " + n + ": Hub_CitySpawn.GateClose, tweens " + iTween.Count(g.Script.gameObject); }
                    return "gate " + n + ": owner " + g.Owner + " cannot be closed from here";
                case "hit":
                    return Hit(n, g);
                default:
                    return DevHelp.Usage("world gate");
            }
        }

        // A ball (not the player) falls onto the middle of the gate's collider, which is what the car
        // does when it drives into it; the ball is removed after three seconds.
        static string Hit(int n, Found g)
        {
            Collider col = g.Script.collider;
            if (col == null) { return "gate " + n + " has no collider on the ShopGate object"; }
            if (col.isTrigger) { return "gate " + n + ": its collider is a trigger, a hit sends no OnCollisionEnter"; }
            Bounds b = col.bounds;
            GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "NorasJalopyModsGateBall";
            ball.transform.localScale = new Vector3(0.4f, 0.4f, 0.4f);
            ball.transform.position = new Vector3(b.center.x, b.max.y + 0.4f, b.center.z);
            Rigidbody body = ball.AddComponent(typeof(Rigidbody)) as Rigidbody;
            body.velocity = new Vector3(0f, -6f, 0f);
            Object.Destroy(ball, 3f);
            return "gate " + n + ": ball dropped onto the collider (" + col.GetType().Name + " bounds " + b.size + "), tweens now " + iTween.Count(g.Script.gameObject);
        }

        // The held button of BoxLogic.Update: openTimer up by the frame time until the crate opens.
        static IEnumerator Hold(BoxLogic box)
        {
            while (box != null && !box.debugOpen && box.readyToOpen)
            {
                if (box.openTimer < 0.7f) { box.openTimer = Mathf.Min(0.7f, box.openTimer + Time.deltaTime); }
                yield return null;
            }
        }

        // route crate <n> empty|open|good <k>: n as "route crates" numbers them.
        internal static string Crate(string[] a)
        {
            var list = DevWorld.CrateList();
            int n;
            if (a.Length < 3 || (n = DevWorld.CrateNumber(list, a[1])) < 0) { return DevHelp.Usage("route crate"); }
            if (n < 1 || n > list.Count) { return list.Count == 0 ? "no crates in the scene" : "crate 1.." + list.Count; }
            DevWorld.Crate c = list[n - 1];
            switch (a[2].ToLowerInvariant())
            {
                case "empty":
                    // As if spawned with no items: the goods are removed and the count is 0, without the
                    // game's RemoveContent (which would unfold the crate).
                    if (c.Contents == null) { return "crate " + n + " has no BoxContents"; }
                    int removed = 0;
                    foreach (Transform slot in c.Contents.slots)
                    {
                        if (slot == null) { continue; }
                        for (int i = slot.childCount - 1; i >= 0; i--) { Object.Destroy(slot.GetChild(i).gameObject); removed++; }
                    }
                    c.Contents.spawnedItems = 0;
                    return "crate " + n + ": " + removed + " items removed, spawnedItems 0";
                case "good":
                    // One good of the kind k (BoxContents.supplies, 0 alcohol to 5 munitions) instead of
                    // the crate's goods, spawned into the first slot as the game's SpawnContents does.
                    int good;
                    if (c.Contents == null) { return "crate " + n + " has no BoxContents"; }
                    if (a.Length < 4 || !int.TryParse(a[3], System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out good)
                        || good < 0 || c.Contents.supplies == null || good >= c.Contents.supplies.Length || c.Contents.supplies[good] == null)
                    {
                        return DevHelp.Usage("route crate");
                    }
                    if (c.Contents.slots == null || c.Contents.slots.Length == 0 || c.Contents.slots[0] == null) { return "crate " + n + " has no slots"; }
                    foreach (Transform slot in c.Contents.slots)
                    {
                        if (slot == null) { continue; }
                        for (int i = slot.childCount - 1; i >= 0; i--) { Object.Destroy(slot.GetChild(i).gameObject); }
                    }
                    Transform first = c.Contents.slots[0];
                    var item = (GameObject)Object.Instantiate(c.Contents.supplies[good], first.position, first.rotation);
                    item.transform.parent = first;
                    item.name = c.Contents.supplies[good].name;
                    var pickup = item.GetComponent(typeof(ObjectPickup)) as ObjectPickup;
                    if (pickup != null) { pickup.crateSpawned = true; }
                    c.Contents.rndContents = good;
                    c.Contents.spawnedItems = 1;
                    return "crate " + n + ": one " + item.name + " (good " + good + ")";
                case "open":
                    // Trigger starts the opening (animator Open); openTimer then runs up by the frame
                    // time as while the button is held, and BoxLogic.Update opens the crate at 0.7 s.
                    BoxLogic box = c.Transform.GetComponentInChildren(typeof(BoxLogic)) as BoxLogic;
                    if (box == null) { return "crate " + n + " has no BoxLogic (locked: call * padLock BreakPadLock next to it, as the crowbar does)"; }
                    if (box.debugOpen) { return "crate " + n + " is open already"; }
                    box.Trigger();
                    DevConsole.Instance.StartCoroutine(Hold(box));
                    return "crate " + n + ": Trigger sent (readyToOpen " + box.readyToOpen + "), holding the button for 0.7 s";
                default:
                    return DevHelp.Usage("route crate");
            }
        }
    }
}
