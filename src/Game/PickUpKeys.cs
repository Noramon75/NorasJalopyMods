using System.Collections.Generic;
using UnityEngine;

namespace NorasJalopyMods
{
    // Travel book, Laika manual, passport, and wallet keys of Extra key bindings (user, 2026-11-28):
    // in the driver's seat with driving mode off, the key does what a click on the item in the car
    // does. All four are tagged "Pickup"; on a click DragRigidbody.Update sets its pickingUp flag and
    // sends the item "PickUp" (MapLogic.PickUp opens the travel book, MagazineLogic.PickUp the
    // manual, ObjectPickup.PickUp takes passport and wallet into the hand). The hook is a prefix in
    // DragRigidbody.Update (the player camera's click handler, every frame) and sends the same.
    // The item must lie in the player's car (the car's hierarchy: door pocket, dashboard); left at
    // home or in the uncle's hand, the key does nothing to take it. A second press puts an item that
    // is still in the hand or open back (user's test, 2026-11-29; removed for a moment and restored,
    // the wallet trouble was a double binding with the game's drop key).
    public static class PickUpKeys
    {
        // The manual's GameObject; DragRigidbody tests the same name (seated, not driving).
        const string ManualName = "LaikaUserManual_2";

        public static void Press(DragRigidbody hands)
        {
            try
            {
                string action = Pressed();
                if (action == null) { return; }
                Component item = Find(action);
                if (item == null) { Missing(action); return; }
                GameObject go = item.gameObject;
                bool inHand = go == hands.isHolding1 || go == hands.isHolding2 || go == hands.isHolding3;
                // Second press (user's test, 2026-11-29): an item still in the hand, or a book that
                // is open, goes back where the player would put it. A held item is not in the car's
                // hierarchy (it hangs under the camera), so the car test is on its place instead.
                if (inHand) { PutBackHeld(action, item, hands); return; }
                if (IsOpen(item)) { PutBackOpen(action, item); return; }
                if (!ExtraButtons.OwnCar(item)) { Missing(action); return; }
                // A click needs the item's collider (an open book disables its own) and a free hand
                // routine: no pick-up running, no book open (they disable the player's controller).
                var player = hands.transform.parent == null ? null : hands.transform.parent.GetComponent(typeof(RigidbodyController)) as RigidbodyController;
                if (item.collider == null || !item.collider.enabled || hands.pickingUp || player == null || !player.enabled)
                {
                    Messages.Show("ExtraButtons." + action + ".Busy", "Extra buttons: " + action + " cannot be taken now");
                    return;
                }
                Messages.Show("ExtraButtons." + action, "Extra buttons: " + action);
                if (item is PassportLogic || item is Wallet) { Remember(go); }
                hands.pickingUp = true;
                go.SendMessage("PickUp", SendMessageOptions.DontRequireReceiver);
            }
            catch (System.Exception e) { Settings.Log("pick-up key: " + e.Message); }
        }

        static void Missing(string action)
        {
            Messages.Show("ExtraButtons." + action + ".Missing", "Extra buttons: " + action + " not in the car");
        }

        // An open book has its collider off (PickUp) and isBookOpen on (set when the opening tween
        // ends); MapLogic and MagazineLogic both keep isBookOpen.
        static bool IsOpen(Component item)
        {
            var map = item as MapLogic;
            if (map != null) { return map.isBookOpen && item.collider != null && !item.collider.enabled; }
            var manual = item as MagazineLogic;
            return manual != null && manual.isBookOpen && item.collider != null && !item.collider.enabled;
        }

        // Passport and wallet: what DragRigidbody.DropOffCheck and ObjectPickup.DropOff do when
        // the player drops the item onto its place (PassportLoc, WalletLoc: the first of the
        // item's dropOffPoints). The 0.2 s iTween of DropOff is skipped; the end state of
        // DropOffSecure is set directly, as InsertKey does (its test 12: the tween failed).
        // Where passport and wallet lay before the key took them: their parent and local pose. They
        // have no drop-off point the put-back could use (user's test 4 of 2.1, 2026-11-29: "no
        // place"), so the key puts them back exactly where they were.
        struct Place { public Transform Parent; public Vector3 Position; public Quaternion Rotation; public bool[] Triggers; }
        static readonly Dictionary<int, Place> places = new Dictionary<int, Place>();

        static void Remember(GameObject item)
        {
            if (item.transform.parent == null) { return; }
            Collider[] colliders = item.GetComponents<Collider>();
            var triggers = new bool[colliders.Length];
            for (int i = 0; i < colliders.Length; i++) { triggers[i] = colliders[i].isTrigger; }
            places[item.GetInstanceID()] = new Place { Parent = item.transform.parent, Position = item.transform.localPosition, Rotation = item.transform.localRotation, Triggers = triggers };
        }

        // Taken by mouse (not remembered): the place named in the car, PassportLoc or WalletLoc.
        static Place? FindPlace(Component item)
        {
            Place known;
            if (places.TryGetValue(item.gameObject.GetInstanceID(), out known) && known.Parent != null) { return known; }
            GameObject car = GameObject.FindWithTag("CarLogic");
            if (car == null) { return null; }
            string name = item is PassportLogic ? "PassportLoc" : "WalletLoc";
            foreach (Transform t in car.transform.root.GetComponentsInChildren(typeof(Transform), true))
            {
                if (t.name == name) { return new Place { Parent = t, Position = Vector3.zero, Rotation = Quaternion.identity }; }
            }
            return null;
        }

        static void PutBackHeld(string action, Component item, DragRigidbody hands)
        {
            var pickup = item as ObjectPickup;
            if (pickup == null && item != null) { pickup = item.GetComponent(typeof(ObjectPickup)) as ObjectPickup; }
            Place? found = FindPlace(item);
            GameObject held = pickup == null ? item.gameObject : pickup.gameObject;
            HoldingLogic holder = found.HasValue ? found.Value.Parent.GetComponent(typeof(HoldingLogic)) as HoldingLogic : null;
            string reason = !found.HasValue ? "no place" : holder != null && TakenByOther(holder, held) ? "place taken"
                : hands.droppingOff ? "dropping off" : hands.pickingUp ? "picking up" : null;
            if (reason != null)
            {
                Messages.Show("ExtraButtons." + action + ".Busy", "Extra buttons: " + action + " cannot be put back now (" + reason + ")");
                return;
            }
            if (hands.isHolding1 == held) { if (hands.isHolding2 != null) { hands.Holding2ToHands(); } else { hands.isHolding1 = null; } }
            else if (hands.isHolding2 == held) { hands.isHolding2 = null; }
            else if (hands.isHolding3 == held) { hands.isHolding3 = null; }
            iTween.Stop(held);
            foreach (Transform t in held.GetComponentsInChildren(typeof(Transform))) { t.gameObject.layer = LayerMask.NameToLayer("Default"); }
            Place to = found.Value;
            held.transform.parent = to.Parent;
            held.transform.localPosition = to.Position;
            held.transform.localRotation = to.Rotation;
            // A held item has trigger colliders (ObjectPickup.MoveToSlotN); in place they get back
            // the state they had before (remembered at the pick-up, else solid), so a click or the
            // key can take the item again.
            Collider[] colliders = held.GetComponents<Collider>();
            for (int i = 0; i < colliders.Length; i++)
            {
                colliders[i].isTrigger = to.Triggers != null && i < to.Triggers.Length && to.Triggers[i];
                colliders[i].enabled = true;
            }
            if (holder != null)
            {
                if (pickup != null) { pickup.targetDropOff = holder.gameObject; }
                holder.targetObject = held;
                holder.SendMessage("DropOff", SendMessageOptions.DontRequireReceiver);
            }
            held.SendMessage("AllowFunctionality", SendMessageOptions.DontRequireReceiver);
            Messages.Show("ExtraButtons." + action + ".PutBack", "Extra buttons: " + action + " put back");
        }

        // The place counts as taken only by another item: HoldingLogic.isOccupied stays set after the
        // item is taken by key (the game clears it only when the item's placedAt is picked up), so a
        // set flag with nothing in the place is free (user's test 4 of 2.1, 2026-11-29: P and C
        // always said "cannot be put back now").
        static bool TakenByOther(HoldingLogic place, GameObject held)
        {
            if (!place.isOccupied) { return false; }
            foreach (Transform child in place.transform)
            {
                if (child.gameObject != held && child.GetComponent(typeof(ObjectPickup)) != null) { return true; }
            }
            return false;
        }

        // Travel book and manual close on the drop key, the key bound to getting out, or pause
        // (MapLogic.Update, MagazineLogic.Update); those tests read Input, so the same steps run
        // here. The manual has the method Close (and ZoomOutClose when zoomed); the travel book's
        // closing is inline in its Update and is repeated: the page parts off, the closing
        // animation, the tween back to the door pocket that ends in ResumeCamera.
        static void PutBackOpen(string action, Component item)
        {
            var camera = Camera.main;
            var hands = camera == null ? null : camera.GetComponent(typeof(DragRigidbody)) as DragRigidbody;
            var menu = camera == null ? null : camera.GetComponent(typeof(mainMenu)) as mainMenu;
            if (hands == null || menu == null || hands.inputRestrictDropPress)
            {
                Messages.Show("ExtraButtons." + action + ".Busy", "Extra buttons: " + action + " cannot be put back now");
                return;
            }
            Messages.Show("ExtraButtons." + action + ".PutBack", "Extra buttons: " + action + " put back");
            var map = item as MapLogic;
            if (map != null) { CloseMap(map, menu); return; }
            var manual = (MagazineLogic)item;
            manual.isBookOpen = false;
            iTween.Stop(manual.gameObject);
            if (manual.isZoomed)
            {
                manual.ZoomOutClose();
                manual.gameObject.collider.enabled = true;
            }
            else { manual.Close(); }
            menu.restrictPause = false;
        }

        // The body of MapLogic.Update's closing branch (game 1.0), in the same order.
        static void CloseMap(MapLogic map, mainMenu menu)
        {
            map.isBookOpen = false;
            map.pageNumber = 0;
            menu.restrictPause = false;
            ((SphereCollider)map.pageTurnerL.GetComponent(typeof(SphereCollider))).enabled = false;
            ((SphereCollider)map.pageTurnerR.GetComponent(typeof(SphereCollider))).enabled = true;
            map.pageTurnerL.SetActive(false);
            map.pageTurnerR.SetActive(false);
            for (int i = 0; i < map.routeText1.Length; i++)
            {
                var relay = map.routeText1[i].GetComponent(typeof(MapRelay)) as MapRelay;
                if (relay != null && relay.spawnedRoute != null) { relay.spawnedRoute.SetActive(false); }
                map.routeText1[i].SetActive(false);
            }
            map.driveHomeText.SetActive(false);
            map.changeDirectionText.SetActive(false);
            map.eventHeader.SetActive(false);
            map.eventBody.SetActive(false);
            map.statsHeader.SetActive(false);
            for (int j = 0; j < map.stats.Length; j++) { map.stats[j].SetActive(false); }
            map.restartHeader.SetActive(false);
            map.restartYes.SetActive(false);
            map.restartNo.SetActive(false);
            map.unlockHeader.SetActive(false);
            map.unlockIconTitle.SetActive(false);
            map.unlockIconDescription.SetActive(false);
            map.unlockBigIcon.SetActive(false);
            for (int k = 0; k < map.unlockIcons.Length; k++) { map.unlockIcons[k].SetActive(false); }
            map.dateText.SetActive(false);
            map.titleText.SetActive(false);
            ((Animator)map.animatedBook.GetComponent(typeof(Animator))).SetBool("isBookOpen", false);
            var director = map.director.GetComponent(typeof(RouteGenerator)) as RouteGenerator;
            int level = director.routeLevel;
            map.destinations[level].SetActive(false);
            if (level - 1 >= 0) { map.destinations[level - 1].SetActive(false); }
            map.audio.PlayOneShot(map.audioPageTurn, 1f);
            iTween.MoveTo(map.gameObject, iTween.Hash("position", map.doorLoc, "delay", 0.5f, "time", 1f, "easetype", "easeinquad", "oncomplete", "ResumeCamera", "oncompletetarget", map.gameObject));
            iTween.RotateTo(map.gameObject, iTween.Hash("rotation", map.doorLoc, "delay", 0.5f, "time", 1f, "easetype", "easeinquad"));
            map.gameObject.collider.enabled = true;
            ((BoxCollider)map.inputBlocker.GetComponent(typeof(BoxCollider))).enabled = false;
        }

        static string Pressed()
        {
            foreach (string action in new[] { "TravelBook", "Manual", "Passport", "Wallet" })
            {
                if (ExtraButtons.Pressed(action)) { return action; }
            }
            return null;
        }

        // FindObjectOfType sees only active objects: the travel book and the manual are inactive
        // in the uncle's hand until he hands them over.
        static Component Find(string action)
        {
            switch (action)
            {
                case "TravelBook": return Object.FindObjectOfType(typeof(MapLogic)) as Component;
                case "Passport": return Object.FindObjectOfType(typeof(PassportLogic)) as Component;
                case "Wallet": return Object.FindObjectOfType(typeof(Wallet)) as Component;
                case "Manual":
                    foreach (Object o in Object.FindObjectsOfType(typeof(MagazineLogic)))
                    {
                        var m = o as MagazineLogic;
                        if (m != null && m.name == ManualName) { return m; }
                    }
                    return null;
            }
            return null;
        }
    }
}
