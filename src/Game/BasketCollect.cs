using System;
using System.Reflection;
using UnityEngine;

namespace NorasJalopyMods
{
    // Basket collects (docs/basket-collect.md): with a carried container in a hand (an item with
    // its own InventoryLogic that is not a home inventory, such as the shop basket), a
    // clicked item goes into the container instead of staying in a hand.
    //
    // The game's pick-up (ObjectPickup.PickUp) always puts the item into the first free hand: with
    // the basket in hand 1 the item lands in hand 2, never in hand 1. The player then has to bring
    // the item to hand 1 and click the basket, which runs InventoryLogic.Trigger on isHolding1.
    // The mod does the same once the pick-up has finished:
    //   PickingUp  the prefix of PickUp decided to collect; wait until DragRigidbody.pickingUp and
    //              the item's isTweenTransition are both off (the item has reached its hand).
    //   Settling   wait two more frames: MoveToSlot1/2/3 set the item's layer and rotation one
    //              frame after the tween, which would undo the placement in the basket.
    //   (collect)  the hand fields become (item, other hands in order) without moving anything,
    //              and the basket's InventoryLogic.InstantTrigger places isHolding1 like a click
    //              on the basket does, only without the 0.25 s tween. It ends with isHolding1 =
    //              null and MoveItemsRightInventory, which gives back the other hands in their old
    //              order (BasketRules.Arrange/AfterPlacement), so the basket stays where it was.
    //   Placing    larger sizes are placed by a coroutine one frame later; wait until the item
    //              has left the hands.
    // Whether the item fits is checked before (the same tests InstantTrigger and its
    // InstantCheckSpaceFor* make), so a refusal never reaches the game, which would play the error
    // sound; the item then simply stays in its hand as in the game.
    public static class BasketCollect
    {
        const string Prefix = "Basket collects: ";
        // A pick-up and placement takes about 0.3 s; after this the attempt is given up.
        const float Timeout = 3f;
        // Frames after the end of the pick-up tween before the placement (see Settling above).
        const int SettleFrames = 2;

        enum Phase { Idle, PickingUp, Settling, Placing }

        static bool? enabled;
        static Phase phase;
        static ObjectPickup item;
        static GameObject basket;
        static float since;
        static int settleUntil;
        static float settleUntilTime;
        // The last collected item, watched for a moment: something that pulls it out of the basket
        // again (as PortableFuel did before the wait for it) shows up in the log.
        static ObjectPickup watched;
        static GameObject watchedBasket;
        static float watchUntil;
        const float WatchTime = 2f;

        // InventoryLogic's own busy flags (private): set while it places an item.
        static readonly FieldInfo TweenTransition = typeof(InventoryLogic).GetField("tweenTransition", BindingFlags.NonPublic | BindingFlags.Instance);
        static readonly FieldInfo ClickBlock = typeof(InventoryLogic).GetField("inventoryClickBlock", BindingFlags.NonPublic | BindingFlags.Instance);

        static bool On
        {
            get
            {
                if (enabled == null) { enabled = Settings.On(ModKeys.BasketCollects); }
                return enabled.Value;
            }
        }

        // Prefix of ObjectPickup.PickUp. DragRigidbody.Update sets pickingUp and sends "PickUp" to
        // the clicked item; the decision is made here, the placement after the pick-up (Tick).
        public static void BeforePickUp(ObjectPickup clicked)
        {
            if (!On || clicked == null) { return; }
            try { Decide(clicked); }
            catch (Exception e) { Settings.Log("basket collects: " + e.Message); Reset(); }
        }

        // Prefix of DragRigidbody.Update (every frame): runs the state machine.
        public static void Tick(DragRigidbody hands)
        {
            if (watched != null)
            {
                try { Watch(hands); }
                catch (Exception e) { Settings.Log("basket collects: " + e.Message); watched = null; }
            }
            if (phase == Phase.Idle) { return; }
            try { Step(hands); }
            catch (Exception e) { Settings.Log("basket collects: " + e.Message); Reset(); }
        }

        static void Decide(ObjectPickup clicked)
        {
            DragRigidbody hands = Hands();
            if (hands == null) { return; }
            Debug("click " + clicked.name + "; hands " + Describe(hands));
            watched = null;
            if (phase != Phase.Idle)
            {
                Debug("normal pick-up: still busy with " + Name(item));
                return;
            }
            GameObject[] held = Held(hands);
            bool any = false;
            for (int i = 0; i < 3; i++) { any |= Carried(held[i]) != null; }
            if (!any)
            {
                for (int i = 0; i < 3; i++)
                {
                    if (held[i] != null) { Debug("hand " + (i + 1) + " " + Inventories(held[i])); }
                }
                Screen("normal pick-up: no basket in a hand");
                return;
            }
            string reason = Refusal(clicked, held);
            if (reason != null) { Screen("normal pick-up: " + reason); return; }
            // The first basket in hand order that has room for the item; a full one is skipped.
            int basketHand = -1;
            string refusals = "";
            for (int i = 0; i < 3 && basketHand < 0; i++)
            {
                InventoryLogic inventory = Carried(held[i]);
                if (inventory == null) { continue; }
                Debug("basket " + held[i].name + " in hand " + (i + 1) + ", free slots " + inventory.slotsAvailable + ", inventory " + inventory.name + (inventory.gameObject.activeInHierarchy ? " active" : " inactive"));
                string unfit = Unfit(clicked, inventory);
                if (unfit == null) { basketHand = i; }
                else { refusals += (refusals.Length == 0 ? "" : "; ") + "hand " + (i + 1) + ": " + unfit; }
            }
            if (basketHand < 0) { Screen("normal pick-up: " + refusals); return; }
            item = clicked;
            basket = held[basketHand];
            since = Time.time;
            phase = Phase.PickingUp;
            Screen("collect: waiting for the pick-up (" + BasketRules.SizeName(clicked.dimensionX, clicked.dimensionY, clicked.dimensionZ) + ")");
        }

        // Why the clicked item is not collected into any basket, or null; whether it fits is
        // checked per basket (Unfit).
        static string Refusal(ObjectPickup clicked, GameObject[] held)
        {
            GameObject go = clicked.gameObject;
            for (int i = 0; i < 3; i++)
            {
                // Items lying in a carried basket are taken out as usual.
                if (held[i] != null && go.transform.IsChildOf(held[i].transform)) { return go == held[i] ? "the item is already in hand " + (i + 1) : "the item lies in " + held[i].name + " in hand " + (i + 1); }
            }
            if (BasketRules.FreeHand(held) < 0) { return "no free hand (the game refuses the pick-up)"; }
            if (Carried(go) != null) { return "the item is a container itself"; }
            return null;
        }

        // Why the item cannot go into the inventory now, or null. The tests of InstantTrigger and
        // the click on an inventory (DragRigidbody: wheels and the car jack have their own paths;
        // InventoryLogic.Trigger: no key, passport, or wallet).
        static string Unfit(ObjectPickup p, InventoryLogic inventory)
        {
            if (BasketRules.IsPersonal(p.name, p.objectID)) { return p.name + " never goes into an inventory"; }
            if (p.name == "Wheel" || p.GetComponent(typeof(CarJack)) != null) { return "wheels and the car jack are not collected"; }
            if (p.connectedTo != null) { return "the item is connected to another item"; }
            if (inventory.inventorySlots == null || inventory.slotsAvailable == 0 || inventory.slotsAvailable > inventory.inventorySlots.Length) { return "the basket is full"; }
            string size = BasketRules.SizeName(p.dimensionX, p.dimensionY, p.dimensionZ);
            switch (BasketRules.ShapeOf(p.dimensionX, p.dimensionY, p.dimensionZ))
            {
                case BasketRules.Shape.Small:
                    return FirstFree(inventory) == null ? "the basket is full" : null;
                case BasketRules.Shape.Tall:
                    return TallSlot(inventory) == null ? "no free place for a tall item (" + size + ")" : null;
                case BasketRules.Shape.Slots:
                    return FreeSlotGroup(SlotArray(inventory, size)) ? null : "no free place for size " + size;
                default:
                    return "the game has no place for size " + size;
            }
        }

        static void Step(DragRigidbody hands)
        {
            if (item == null || basket == null) { Done("given up: the item or the basket is gone"); return; }
            if (Time.time - since > Timeout + Math.Max(0f, settleUntilTime - since)) { Done("given up after " + Timeout + " s in phase " + phase + "; " + Name(item) + " stays where it is; hands " + Describe(hands)); return; }
            switch (phase)
            {
                case Phase.PickingUp:
                    if (hands.pickingUp || item.isTweenTransition) { return; }
                    int hand = HandOf(hands, item.gameObject);
                    if (hand < 0) { Done("normal: the game did not take " + item.name + " into a hand; hands " + Describe(hands)); return; }
                    Debug("picked up into hand " + (hand + 1) + "; hands " + Describe(hands));
                    phase = Phase.Settling;
                    settleUntil = Time.frameCount + SettleFrames;
                    settleUntilTime = Time.time + FuelDelay(item);
                    if (settleUntilTime > Time.time) { Debug("petrol can: waiting " + (settleUntilTime - Time.time).ToString("0.00") + " s for its own hand move"); }
                    return;
                case Phase.Settling:
                    if (Time.frameCount < settleUntil || Time.time < settleUntilTime || hands.pickingUp || hands.droppingOff) { return; }
                    Collect(hands);
                    return;
                case Phase.Placing:
                    if (HandOf(hands, item.gameObject) >= 0) { return; }
                    Finish(hands);
                    return;
            }
        }

        // A petrol can (PortableFuel) answers the end of the pick-up tween (the message MoveToSlot2
        // or MoveToSlot3) itself: StopPouringHands2/3 waits timeToComplete and then parents the can
        // to that hand's holder again, which would pull it out of the basket and leave the basket's
        // slots marked as occupied. The placement waits until that has happened.
        static float FuelDelay(ObjectPickup p)
        {
            PortableFuel fuel = p.GetComponent(typeof(PortableFuel)) as PortableFuel;
            return fuel == null ? 0f : Math.Max(0f, fuel.timeToComplete) + 0.1f;
        }

        // Prefix part of Tick: reports when the last collected item leaves its basket again
        // within WatchTime without being clicked (a click starts a new attempt and ends the watch).
        static void Watch(DragRigidbody hands)
        {
            if (watched == null) { return; }
            if (watchedBasket == null || Time.time > watchUntil) { watched = null; return; }
            if (watched.transform.IsChildOf(watchedBasket.transform))
            {
                MatchLayer(hands, watched.gameObject, watchedBasket);
                return;
            }
            int hand = HandOf(hands, watched.gameObject);
            Screen("taken out again: " + watched.name + " left " + watchedBasket.name + (hand >= 0 ? " into hand " + (hand + 1) : "") + "; parent " + Name(watched.transform.parent) + "; hands " + Describe(hands));
            watched = null;
        }

        // The game puts a placed item on the layer Default. A held basket and its children are on the
        // layer PickUp (MoveToSlot1/2/3), which the hand camera draws with its own view, so the item
        // looked shifted against the basket until the basket was put down (the drop sets every child
        // to Default again). While the basket is held, its items get its layer.
        static void MatchLayer(DragRigidbody hands, GameObject go, GameObject container)
        {
            if (HandOf(hands, container) < 0 || go.layer == container.layer) { return; }
            int layer = container.layer;
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) { t.gameObject.layer = layer; }
            Debug(go.name + " set to the layer of " + container.name + " (" + LayerMask.LayerToName(layer) + ")");
        }

        static void Collect(DragRigidbody hands)
        {
            GameObject go = item.gameObject;
            int itemHand = HandOf(hands, go);
            int basketHand = HandOf(hands, basket);
            if (itemHand < 0 || basketHand < 0)
            {
                Done("normal: " + (itemHand < 0 ? item.name : basket.name) + " left the hands; hands " + Describe(hands));
                return;
            }
            InventoryLogic inventory = Carried(basket);
            if (inventory == null) { Done("normal: " + basket.name + " has no inventory any more"); return; }
            if (Busy(inventory)) { Debug("basket busy, waiting"); return; }
            string reason = Unfit(item, inventory);
            if (reason != null) { Done("normal: " + reason + "; " + item.name + " stays in hand " + (itemHand + 1)); return; }

            GameObject[] before = Held(hands);
            GameObject[] arranged = BasketRules.Arrange(before, itemHand);
            Debug("placing from hand " + (itemHand + 1) + " into " + basket.name + " (free slots " + inventory.slotsAvailable + "); hand fields " + Describe(arranged) + ", expected after " + Describe(BasketRules.AfterPlacement(arranged)));
            Prepare(inventory, item);
            // What the click on an inventory does with isHolding1 before InventoryLogic.Trigger:
            // the item's drop-off points stop glowing.
            if (item.dropOffPoints != null)
            {
                foreach (GameObject point in item.dropOffPoints)
                {
                    HoldingLogic holder = point == null ? null : point.GetComponent(typeof(HoldingLogic)) as HoldingLogic;
                    if (holder != null) { holder.NoLongerHolding(); }
                }
            }
            hands.isHolding1 = arranged[0];
            hands.isHolding2 = arranged[1];
            hands.isHolding3 = arranged[2];
            inventory.InstantTrigger();

            if (go.transform.IsChildOf(basket.transform))
            {
                if (HandOf(hands, go) < 0) { Finish(hands); return; }
                phase = Phase.Placing;
                Debug("placing (one frame); hands " + Describe(hands));
                return;
            }
            // Not placed (should not happen after the tests above): hands and the item as they were.
            if (HandOf(hands, go) == 0)
            {
                hands.isHolding1 = before[0];
                hands.isHolding2 = before[1];
                hands.isHolding3 = before[2];
                // InstantTrigger switched the item's colliders on; held items keep them off (PickUp).
                foreach (Collider c in go.GetComponents<Collider>()) { c.isTrigger = true; c.enabled = false; }
            }
            Done("normal: the game did not place " + item.name + "; hands " + Describe(hands));
        }

        // The inventory's next slot as InstantTrigger expects it. Small items go to
        // nextInventorySlot, which the game's UpdateInventory sets to the first free slot. A tall
        // item goes directly in only when nextInventorySlot has a free slot above it, else the game
        // starts FindNext1x2x1Slot, the animated search; nextInventorySlot is set to the slot that
        // search would find, so the placement is immediate (the game resets it afterwards).
        static void Prepare(InventoryLogic inventory, ObjectPickup p)
        {
            BasketRules.Shape shape = BasketRules.ShapeOf(p.dimensionX, p.dimensionY, p.dimensionZ);
            if (shape == BasketRules.Shape.Small) { inventory.UpdateInventory(); }
            else if (shape == BasketRules.Shape.Tall) { inventory.nextInventorySlot = TallSlot(inventory); }
        }

        static void Finish(DragRigidbody hands)
        {
            string slot = item.inventoryPlacedAt == null ? "?" : item.inventoryPlacedAt.name;
            InventoryLogic inventory = Carried(basket);
            Debug("done: " + item.name + " is in " + basket.name + " (slot " + slot + ", free slots " + (inventory == null ? "?" : inventory.slotsAvailable.ToString()) + "); hands " + Describe(hands));
            Messages.Show(ModKeys.BasketCollects, Prefix + item.name + " into " + basket.name);
            MatchLayer(hands, item.gameObject, basket);
            watched = item;
            watchedBasket = basket;
            watchUntil = Time.time + WatchTime;
            Reset();
        }

        // The end of an attempt that did not collect: the line, then back to idle.
        static void Done(string text)
        {
            Screen(text);
            Reset();
        }

        static void Reset()
        {
            phase = Phase.Idle;
            settleUntilTime = 0f;
            item = null;
            basket = null;
        }

        // A carried container: an InventoryLogic below the item that is not a home inventory. The shop
        // basket's inventory is marked isCrateInventory, which only keeps its contents out of the car's
        // weight, so that flag does not exclude it.
        static InventoryLogic Carried(GameObject go)
        {
            if (go == null) { return null; }
            // Inactive children too: GetComponentInChildren(Type) skips them.
            foreach (Component c in go.GetComponentsInChildren(typeof(InventoryLogic), true))
            {
                InventoryLogic inventory = c as InventoryLogic;
                if (inventory != null && !inventory.isHomeInventory) { return inventory; }
            }
            return null;
        }

        static bool Busy(InventoryLogic inventory)
        {
            return Flag(TweenTransition, inventory) || Flag(ClickBlock, inventory);
        }

        static bool Flag(FieldInfo field, InventoryLogic inventory)
        {
            if (field == null) { return false; }
            object value = field.GetValue(inventory);
            return value is bool && (bool)value;
        }

        // The first free inventory slot (InventoryLogic.UpdateInventory).
        static GameObject FirstFree(InventoryLogic inventory)
        {
            foreach (GameObject slot in inventory.inventorySlots)
            {
                InventoryRelay relay = Relay(slot);
                if (relay != null && !relay.isOccupied) { return slot; }
            }
            return null;
        }

        // The first free slot with a free slot above it (InventoryLogic.FindNext1x2x1Slot).
        static GameObject TallSlot(InventoryLogic inventory)
        {
            foreach (GameObject slot in inventory.inventorySlots)
            {
                InventoryRelay relay = Relay(slot);
                if (relay == null || relay.isOccupied || relay.spaceAbove == null) { continue; }
                InventoryRelay above = Relay(relay.spaceAbove);
                if (above != null && !above.isOccupied) { return slot; }
            }
            return null;
        }

        static Transform[] SlotArray(InventoryLogic inv, string size)
        {
            switch (size)
            {
                case "2x2x1": return inv.slot2x2x1;
                case "3x2x1": return inv.slot3x2x1;
                case "2x1x2": return inv.slot2x1x2;
                case "2x2x2": return inv.slot2x2x2;
                case "2x2x3": return inv.slot2x2x3;
                case "2x1x3": return inv.slot2x1x3;
                case "3x2x3": return inv.slot3x2x3;
                case "4x2x2": return inv.slot4x2x2;
                case "4x2x3": return inv.slot4x2x3;
                case "4x1x1": return inv.slot4x1x1;
                case "4x2x1": return inv.slot4x2x1;
            }
            return null;
        }

        // InstantCheckSpaceFor<size>: a slot group whose cells (InventoryRelay.slots) are all free.
        static bool FreeSlotGroup(Transform[] groups)
        {
            if (groups == null) { return false; }
            foreach (Transform group in groups)
            {
                InventoryRelay relay = group == null ? null : group.GetComponent(typeof(InventoryRelay)) as InventoryRelay;
                if (relay == null || relay.slots == null || relay.slots.Length == 0) { continue; }
                bool free = true;
                foreach (GameObject cell in relay.slots)
                {
                    InventoryRelay c = Relay(cell);
                    if (c == null || c.isOccupied) { free = false; break; }
                }
                if (free) { return true; }
            }
            return false;
        }

        static InventoryRelay Relay(GameObject go)
        {
            return go == null ? null : go.GetComponent(typeof(InventoryRelay)) as InventoryRelay;
        }

        static DragRigidbody Hands()
        {
            Camera cam = Camera.main;
            return cam == null ? null : cam.GetComponent(typeof(DragRigidbody)) as DragRigidbody;
        }

        static GameObject[] Held(DragRigidbody hands)
        {
            return new[] { hands.isHolding1, hands.isHolding2, hands.isHolding3 };
        }

        static int HandOf(DragRigidbody hands, GameObject go)
        {
            if (go == null) { return -1; }
            if (hands.isHolding1 == go) { return 0; }
            if (hands.isHolding2 == go) { return 1; }
            if (hands.isHolding3 == go) { return 2; }
            return -1;
        }

        static string Describe(DragRigidbody hands) { return Describe(Held(hands)); }

        static string Describe(GameObject[] held)
        {
            return "1 " + Name(held[0]) + " | 2 " + Name(held[1]) + " | 3 " + Name(held[2]);
        }

        static string Name(UnityEngine.Object o) { return o == null ? "empty" : o.name; }

        // What a held item has in the way of inventories, for the case that no basket is found.
        static string Inventories(GameObject go)
        {
            ObjectPickup p = go.GetComponent(typeof(ObjectPickup)) as ObjectPickup;
            string text = go.name + " (id " + (p == null ? "-" : p.objectID.ToString()) + ", children " + go.transform.childCount + "): ";
            Component[] found = go.GetComponentsInChildren(typeof(InventoryLogic), true);
            if (found.Length == 0) { return text + "no InventoryLogic"; }
            foreach (Component c in found)
            {
                InventoryLogic inv = (InventoryLogic)c;
                text += inv.name + " active " + inv.gameObject.activeInHierarchy + ", home " + inv.isHomeInventory + ", crate " + inv.isCrateInventory + ", slots " + inv.slotsAvailable + "; ";
            }
            return text;
        }

        // Step lines go to the log only (unthrottled, greppable by the prefix).
        static void Debug(string text)
        {
            if (Messages.Enabled) { Settings.Log(Prefix + text); }
        }

        // Decisions and results also on screen (and in the log as "mod acted"); the key per text
        // keeps a repeat of the same line from flooding the screen.
        static void Screen(string text)
        {
            Messages.Show(ModKeys.BasketCollects + "." + text, Prefix + text);
        }
    }
}
