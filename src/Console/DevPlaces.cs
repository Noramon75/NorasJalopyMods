using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace NorasJalopyMods
{
    // Debug console: the named places of "pos set" (tp) "player|car <place>" beyond the ones DevCommands knows
    // (gate, bridge, border, segment, track): the shops and the motel in the town, the home door and the Laika fan in Berlin,
    // the leg's stop-off, a wreck or a crate of the leg, and the town ahead. Every place is found
    // by its scripts in the spawned scene, not by the prefab fields of Hub_CitySpawn (those are
    // prefabs; the spawned buildings are their clones).
    //
    // The player stands in front of a counter in the shop's customer zone: the shops carry a trigger
    // collider as a child of the object with the Shop, MotelLogic or LaikaBuilding script
    // (MotelPlayerTrigger, LaikaPlayerTrigger), which welcomes the player when he enters it. He is
    // put into the middle of that zone, on the floor, facing the shopkeeper
    // (Shop.shopCharacter, MotelLogic.shopKeeper, LaikaBuilding.shopTeller).
    //
    // Game 1.0 spawns no music shop and no petrol station in the town: Hub_CitySpawn.musicShop and
    // petrolStation are never instantiated; the petrol station is a stop-off of the leg (see
    // StopOffs). Distances are game units (about 2.5 per metre).
    internal static class DevPlaces
    {
        internal static readonly string[] Names = { "laika", "store", "petrol", "motel", "home", "stop", "wreck", "crate", "lock", "destination", "dirt", "grass", "fan", "pump", "room", "lid", "jack" };
        // A dirt or grass surface for the dust test must give this much straight room (units).
        const float SurfaceLength = 40f;
        // The player's distance from a wreck or crate, and the car's from a wreck, beyond its own size.
        const float PlayerGap = 8f;
        // tp player lock [<n>]: in front of a locked crate's padlock, within the reach of a click.
        const float LockGap = 1.2f;
        const float CarGap = 12f;
        // The car stops this far before the town ahead.
        const float BeforeTown = 60f;

        internal static bool Find(string place, string who, string[] a, Vector3 from, out Vector3 target, out Vector3? face, out Quaternion? heading, out string note, out string error)
        {
            target = Vector3.zero;
            face = null;
            heading = null;
            note = "";
            error = null;
            bool car = who == "car";
            switch (place)
            {
                case "laika":
                    if (car) { error = "the car does not go into a shop; tp player laika"; return false; }
                    return Counter(typeof(LaikaPlayerTrigger), from, null, ref target, ref face, ref note, ref error);
                case "store":
                    if (car) { error = "the car does not go into a shop; tp player store"; return false; }
                    return Counter(typeof(MotelPlayerTrigger), from, false, ref target, ref face, ref note, ref error);
                case "petrol":
                    if (car) { return Stop(true, who, from, ref target, ref face, ref heading, ref note, ref error); }
                    return Counter(typeof(MotelPlayerTrigger), from, true, ref target, ref face, ref note, ref error);
                case "motel":
                    return Motel(car, from, ref target, ref face, ref note, ref error);
                case "home":
                    if (car) { error = "tp player home; the car stands at the home gate"; return false; }
                    return Home(ref target, ref face, ref note, ref error);
                case "stop":
                    return Stop(false, who, from, ref target, ref face, ref heading, ref note, ref error);
                case "wreck":
                case "crate":
                case "lock":
                    return Spot(place, who, a, from, ref target, ref face, ref note, ref error);
                case "destination":
                    return Destination(ref target, ref heading, ref note, ref error);
                case "dirt":
                case "grass":
                    return Surface(place == "dirt", from, ref target, ref heading, ref note, ref error);
                case "fan":
                    return DevFan.Place(who, out target, out face, out note, out error);
                case "lid":
                    if (car) { error = "tp player lid; the car stays"; return false; }
                    return FuelLid(ref target, ref face, ref note, ref error);
                case "jack":
                    if (car) { error = "tp player jack; the car stays"; return false; }
                    return Jack(from, ref target, ref face, ref note, ref error);
                case "pump":
                    if (!car) { error = "tp car pump; the player walks to the till with tp player petrol"; return false; }
                    return Pump(from, ref target, ref heading, ref note, ref error);
                case "room":
                    if (car) { error = "tp player room; the car parks with tp car motel"; return false; }
                    return Room(from, ref target, ref face, ref note, ref error);
            }
            error = "no place " + place;
            return false;
        }

        // The middle of the nearest dirt or grass collider as CarLogic's ground rays see them (dirt:
        // layer 14 and tag Dirt, ridingThroughDirt; grass: any collider on layer 17,
        // ridingThroughGrass) that is at least SurfaceLength long, the heading along its longer
        // horizontal side.
        static bool Surface(bool dirt, Vector3 from, ref Vector3 target, ref Quaternion? heading, ref string note, ref string error)
        {
            string kind = dirt ? "dirt (layer 14, tag Dirt)" : "grass (layer 17)";
            Collider best = null;
            float bestDistance = float.MaxValue;
            int count = 0;
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(Collider)))
            {
                Collider c = (Collider)o;
                if (c.isTrigger || (dirt ? c.gameObject.layer != 14 || c.tag != "Dirt" : c.gameObject.layer != 17)) { continue; }
                count++;
                Vector3 size = c.bounds.size;
                if (Mathf.Max(size.x, size.z) < SurfaceLength) { continue; }
                float d = (c.bounds.center - from).sqrMagnitude;
                if (d < bestDistance) { bestDistance = d; best = c; }
            }
            if (best == null) { error = count + " " + kind + " colliders, none " + SurfaceLength + " units long"; return false; }
            Bounds b = best.bounds;
            target = new Vector3(b.center.x, b.max.y, b.center.z);
            heading = Quaternion.LookRotation(b.size.x > b.size.z ? Vector3.right : Vector3.forward, Vector3.up);
            note = ", " + best.name + " (" + count + " " + kind + " colliders), size " + DevCommands.At(b.size);
            return true;
        }

        // Beside the car's fuel lid, out from the body on the lid's own side (the car's lateral axis from its
        // wheels), looking at it: from here the click with an oil bottle, petrol can, or water bottle reaches
        // the tank and the water tank.
        static bool FuelLid(ref Vector3 target, ref Vector3? face, ref string note, ref string error)
        {
            CarLogic car = Scene.LogicOf(Scene.CarObject());
            CarPerformance perf = car == null ? null : car.GetComponent(typeof(CarPerformance)) as CarPerformance;
            Rigidbody body = car == null ? null : Scene.Body(car.transform);
            if (perf == null || body == null || perf.frontLeftTyre == null || perf.rearLeftTyre == null) { error = "no car with its tyres"; return false; }
            FuelSupplyRelay relay = null;
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(FuelSupplyRelay)))
            {
                FuelSupplyRelay r = (FuelSupplyRelay)o;
                if (r.fuelLid != null && r.transform.root == body.transform.root) { relay = r; break; }
            }
            if (relay == null) { error = "the car has no fuel lid"; return false; }
            Vector3 lid = relay.fuelLid.transform.position;
            Vector3 forward = perf.frontLeftTyre.transform.position - perf.rearLeftTyre.transform.position;
            forward.y = 0f;
            Vector3 right = Vector3.Cross(Vector3.up, forward.normalized);
            float side = Vector3.Dot(lid - body.worldCenterOfMass, right) >= 0f ? 1f : -1f;
            target = lid + right * side * LidGap;
            face = lid;
            note = ", the fuel lid at " + lid.ToString("F1");
            return true;
        }

        // Beside the nearest paid car jack that is not under the car and not held, looking at it, so
        // that item hold reaches it (the jack's place depends on the save: the boot, or where it was put
        // down). A shop's jack (not purchased) is left out: taking it makes the shop ask for payment.
        static bool Jack(Vector3 from, ref Vector3 target, ref Vector3? face, ref string note, ref string error)
        {
            CarLogic car = Scene.LogicOf(Scene.CarObject());
            DragRigidbody hands = PlayerHands.Get();
            CarJack best = null;
            float bestDistance = float.MaxValue;
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(CarJack)))
            {
                CarJack j = (CarJack)o;
                if ((car != null && j.gameObject == car.jackInUse) || (hands != null && PlayerHands.Holds(hands, j.gameObject))) { continue; }
                var pickup = j.GetComponent(typeof(ObjectPickup)) as ObjectPickup;
                if (pickup != null && !pickup.isPurchased) { continue; }
                float d = (j.transform.position - from).sqrMagnitude;
                if (d < bestDistance) { bestDistance = d; best = j; }
            }
            if (best == null) { error = "no free paid car jack in the scene (item give CarJack)"; return false; }
            Vector3 at = best.transform.position;
            Vector3 away = from - at;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) { away = Vector3.forward; }
            target = at + away.normalized * JackGap;
            face = at;
            note = ", the jack " + best.name + " at " + at.ToString("F1");
            return true;
        }

        // The player's distance from the jack (units).
        const float JackGap = 2f;

        // The player's distance from the fuel lid (units).
        const float LidGap = 2.4f;

        // The customer zone in front of a counter. petrol: null for any, false for the market (a Shop
        // without pumps), true for the petrol station.
        static bool Counter(Type trigger, Vector3 from, bool? petrol, ref Vector3 target, ref Vector3? face, ref string note, ref string error)
        {
            Component best = null;
            float bestDistance = float.MaxValue;
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(trigger))
            {
                Component t = (Component)o;
                if (t.transform.parent == null) { continue; }
                Shop shop = t.transform.parent.GetComponent(typeof(Shop)) as Shop;
                if (petrol != null && (shop == null || DevWorld.IsPetrol(shop) != petrol.Value)) { continue; }
                float d = (t.transform.position - from).magnitude;
                if (d < bestDistance) { bestDistance = d; best = t; }
            }
            if (best == null)
            {
                error = trigger == typeof(LaikaPlayerTrigger) ? "no Laika shop in the scene (the closed one in Berlin has none)"
                    : petrol == true ? "no petrol station in the scene (it is a stop-off of the leg)" : "no shop in the scene";
                return false;
            }
            Transform keeper = null;
            Shop s = best.transform.parent.GetComponent(typeof(Shop)) as Shop;
            LaikaBuilding laika = best.transform.parent.GetComponent(typeof(LaikaBuilding)) as LaikaBuilding;
            if (s != null && s.shopCharacter != null) { keeper = s.shopCharacter.transform; }
            else if (laika != null && laika.shopTeller != null) { keeper = laika.shopTeller.transform; }
            Zone(best, keeper, ref target, ref face);
            note = ", " + best.transform.parent.name;
            return true;
        }

        // The middle of the trigger zone at its floor level, facing the keeper (else along the zone's
        // own forward).
        static void Zone(Component trigger, Transform keeper, ref Vector3 target, ref Vector3? face)
        {
            Collider c = trigger.collider;
            target = c != null ? new Vector3(c.bounds.center.x, c.bounds.min.y + 0.5f, c.bounds.center.z) : trigger.transform.position;
            face = keeper != null ? keeper.position : target + trigger.transform.forward;
        }

        // The motel's reception: the customer zone in front of the desk (the player), or the parking
        // zone (the car).
        static bool Motel(bool car, Vector3 from, ref Vector3 target, ref Vector3? face, ref string note, ref string error)
        {
            float distance;
            MotelLogic motel = DevWorld.Nearest(typeof(MotelLogic), from, float.MaxValue, out distance) as MotelLogic;
            if (motel == null) { error = "no motel in the scene"; return false; }
            note = ", " + motel.name;
            if (car)
            {
                Collider parking = motel.parkingTrigger == null ? null : motel.parkingTrigger.collider;
                if (parking == null) { error = "the motel has no parking zone"; return false; }
                target = new Vector3(parking.bounds.center.x, parking.bounds.min.y + 0.5f, parking.bounds.center.z);
                return true;
            }
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(MotelPlayerTrigger)))
            {
                MotelPlayerTrigger t = (MotelPlayerTrigger)o;
                if (t.transform.parent != motel.transform) { continue; }
                Zone(t, motel.shopKeeper == null ? null : motel.shopKeeper.transform, ref target, ref face);
                return true;
            }
            if (motel.lobbyNode == null) { error = "the motel has no customer zone"; return false; }
            target = motel.lobbyNode.position;
            face = motel.shopKeeper == null ? (Vector3?)null : motel.shopKeeper.transform.position;
            note += " (lobby node)";
            return true;
        }

        // The car beside the nearest pump (a town market's or a petrol station's), with its fuel lid
        // (the installed tank's EngineComponent.fuelLid, the point RefuelLogic measures to) PumpGap
        // from the nozzle's holder on the pump (RefuelLogic.holderObj), so that the player takes the
        // nozzle, fills the car, puts the nozzle back, and pays at the till. The car's side of the
        // pump: at a petrol station the side of its stop-off target on the road
        // (SpawnContinue.stopOffTarget, within RoadNear), parallel to the road; elsewhere the side
        // where the car stands now, along the pump's nearest horizontal axis. The car is turned so
        // that its lid side faces the pump.
        const float PumpGap = 3f;
        const float RoadNear = 60f;

        static bool Pump(Vector3 from, ref Vector3 target, ref Quaternion? heading, ref string note, ref string error)
        {
            RefuelLogic nozzle = null;
            float best = float.MaxValue;
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(RefuelLogic)))
            {
                RefuelLogic r = (RefuelLogic)o;
                if (r.holderObj == null) { continue; }
                float d = (r.holderObj.transform.position - from).sqrMagnitude;
                if (d < best) { best = d; nozzle = r; }
            }
            if (nozzle == null) { error = "no petrol pump in the scene (the petrol station is a stop-off of the leg)"; return false; }
            CarLogic logic = Scene.LogicOf(Scene.CarObject());
            Rigidbody body = logic == null ? null : Scene.Body(logic.transform);
            CarPerformance performance = logic == null ? null : logic.GetComponent(typeof(CarPerformance)) as CarPerformance;
            EngineComponent tank = performance == null || performance.installedFuelTank == null ? null : performance.installedFuelTank.GetComponent(typeof(EngineComponent)) as EngineComponent;
            if (body == null) { error = "no car"; return false; }
            if (tank == null || tank.fuelLid == null) { error = "no fuel tank in the car"; return false; }
            Vector3 pump = nozzle.holderObj.transform.position;
            Transform road = null;
            float roadDistance = RoadNear * RoadNear;
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(SpawnContinue)))
            {
                SpawnContinue segment = (SpawnContinue)o;
                if (segment.stopOffTarget == null) { continue; }
                float d = (segment.stopOffTarget.position - pump).sqrMagnitude;
                if (d < roadDistance) { roadDistance = d; road = segment.stopOffTarget; }
            }
            // From the pump towards the car's side (toRoad), and the car's direction across it (along).
            Vector3 toRoad, along;
            if (road != null)
            {
                along = road.forward;
                along.y = 0f;
                if (along.sqrMagnitude < 0.01f) { along = Vector3.forward; }
                along.Normalize();
                toRoad = road.position - pump;
                toRoad.y = 0f;
                toRoad -= along * Vector3.Dot(toRoad, along);
                if (toRoad.sqrMagnitude < 0.01f) { toRoad = Vector3.Cross(Vector3.up, along); }
                toRoad.Normalize();
            }
            else
            {
                Transform t = nozzle.holderObj.transform;
                Vector3 toCar = body.position - pump;
                toCar.y = 0f;
                toRoad = Vector3.forward;
                float bestDot = float.MinValue;
                foreach (Vector3 axis in new[] { t.forward, -t.forward, t.right, -t.right })
                {
                    Vector3 flat = new Vector3(axis.x, 0f, axis.z);
                    if (flat.sqrMagnitude < 0.01f) { continue; }
                    float d = Vector3.Dot(flat.normalized, toCar);
                    if (d > bestDot) { bestDot = d; toRoad = flat.normalized; }
                }
                along = Vector3.Cross(Vector3.up, toRoad);
            }
            // The lid's place in the car, upright; the heading (along the road or against it) that
            // puts it on the pump's side.
            Quaternion upright = Quaternion.Euler(0f, body.rotation.eulerAngles.y, 0f);
            Vector3 lid = Quaternion.Inverse(upright) * (tank.fuelLid.transform.position - body.position);
            Quaternion turn = Quaternion.LookRotation(along, Vector3.up);
            if (Vector3.Dot(turn * lid, toRoad) > 0f) { turn = Quaternion.LookRotation(-along, Vector3.up); }
            Vector3 offset = turn * lid;
            offset.y = 0f;
            target = pump + toRoad * PumpGap - offset;
            target.y = pump.y;
            heading = turn;
            note = ", pump " + nozzle.holderObj.name + ", fuel lid " + PumpGap.ToString("0.#", CultureInfo.InvariantCulture) + " units from the nozzle holder"
                + (road == null ? ", on the car's side of the pump" : ", on the road's side");
            return true;
        }

        // In front of the door of the motel room the desk handed the key for (MotelLogic.roomNumber
        // once paid; the room's door opens with that key), on the side away from the room's bed,
        // facing the door.
        static bool Room(Vector3 from, ref Vector3 target, ref Vector3? face, ref string note, ref string error)
        {
            float distance;
            MotelLogic motel = DevWorld.Nearest(typeof(MotelLogic), from, float.MaxValue, out distance) as MotelLogic;
            if (motel == null) { error = "no motel in the scene"; return false; }
            if (!motel.hasPaid) { error = "no room paid at the desk yet (the key comes with the payment)"; return false; }
            int n = motel.roomNumber;
            if (motel.roomDoors == null || n < 0 || n >= motel.roomDoors.Length || motel.roomDoors[n] == null) { error = "the motel has no door for room " + n; return false; }
            Vector3 door = motel.roomDoors[n].transform.position;
            Vector3 bed = motel.roomBeds != null && n < motel.roomBeds.Length && motel.roomBeds[n] != null ? motel.roomBeds[n].transform.position : motel.transform.position;
            Vector3 outside = door - bed;
            outside.y = 0f;
            if (outside.sqrMagnitude < 0.01f) { outside = -motel.roomDoors[n].transform.forward; }
            target = door + outside.normalized * 2.5f;
            face = door;
            EnvironmentDoors lockable = motel.roomDoors[n].GetComponentInChildren(typeof(EnvironmentDoors)) as EnvironmentDoors;
            note = ", " + motel.name + " room " + n + (lockable == null ? "" : lockable.isLocked ? ", door locked (opens with the key)" : ", door unlocked");
            return true;
        }

        // Berlin's home door: the door of the home scene (HomeLogic's building), approached from the
        // car's start place outside.
        static bool Home(ref Vector3 target, ref Vector3? face, ref string note, ref string error)
        {
            HomeLogic home = UnityEngine.Object.FindObjectOfType(typeof(HomeLogic)) as HomeLogic;
            if (home == null) { error = "no home in the scene (only Berlin has one)"; return false; }
            EnvironmentDoors best = null;
            int count = 0;
            foreach (EnvironmentDoors d in home.transform.root.GetComponentsInChildren<EnvironmentDoors>(true))
            {
                count++;
                if (best == null || (d.name.IndexOf("front", StringComparison.OrdinalIgnoreCase) >= 0 && best.name.IndexOf("front", StringComparison.OrdinalIgnoreCase) < 0)) { best = d; }
            }
            if (best == null) { error = "the home has no door"; return false; }
            Vector3 outside = home.carStartLoc != null ? home.carStartLoc.position : best.transform.position - best.transform.forward * 8f;
            Vector3 dir = outside - best.transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) { dir = -best.transform.forward; }
            target = best.transform.position + dir.normalized * 6f;
            face = best.transform.position;
            note = ", door " + best.name + " (of " + count + ")";
            return true;
        }

        // The leg's stop-off, found by its instance: the scrapyard, else the petrol station (a Shop
        // with pumps). The car goes to the stop-off's target on the road segment
        // (SpawnContinue.stopOffTarget, where SpawnStopOff puts the instance, with that heading); the
        // player to the scrapyard's gate lock or the petrol station's counter.
        static bool Stop(bool petrolOnly, string who, Vector3 from, ref Vector3 target, ref Vector3? face, ref Quaternion? heading, ref string note, ref string error)
        {
            Transform stop = null;
            float distance;
            ScrapYard yard = petrolOnly ? null : DevWorld.Nearest(typeof(ScrapYard), from, float.MaxValue, out distance) as ScrapYard;
            if (yard != null) { stop = yard.transform; note = ", scrapyard"; }
            Shop petrol = null;
            if (stop == null)
            {
                foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(Shop)))
                {
                    Shop s = (Shop)o;
                    if (DevWorld.IsPetrol(s)) { petrol = s; stop = s.transform; note = ", petrol station"; break; }
                }
            }
            if (stop == null) { error = petrolOnly ? "no petrol station in the scene (it is a stop-off of the leg)" : "no stop-off in the scene (a route with a stop-off of its own: route create 0 4 1 0 0)"; return false; }
            // The stop-off target of the segment that spawned it: the one nearest to the instance.
            Transform at = null;
            float best = float.MaxValue;
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(SpawnContinue)))
            {
                SpawnContinue segment = (SpawnContinue)o;
                if (segment.stopOffTarget == null) { continue; }
                float d = (segment.stopOffTarget.position - stop.position).magnitude;
                if (d < best) { best = d; at = segment.stopOffTarget; }
            }
            if (who == "car")
            {
                if (at == null) { error = "no stop-off target on the road"; return false; }
                target = at.position;
                heading = Quaternion.Euler(0f, at.eulerAngles.y, 0f);
                return true;
            }
            if (yard != null)
            {
                // In front of the gate lock (the engine on the gate), towards the road.
                Transform lockPart = yard.gateEngine != null ? yard.gateEngine.transform : yard.gateObj != null ? yard.gateObj.transform : yard.transform;
                Vector3 toRoad = at != null ? at.position - lockPart.position : lockPart.forward;
                toRoad.y = 0f;
                target = lockPart.position + (toRoad.sqrMagnitude < 0.01f ? Vector3.forward : toRoad.normalized) * 8f;
                face = lockPart.position;
                return true;
            }
            return Counter(typeof(MotelPlayerTrigger), from, true, ref target, ref face, ref note, ref error);
        }

        // The nth wreck or crate of the leg (as "route wrecks" and "route crates" number them), the player a few
        // units before it towards where he is now, the car a little further.
        static bool Spot(string kind, string who, string[] a, Vector3 from, ref Vector3 target, ref Vector3? face, ref string note, ref string error)
        {
            int n;
            bool crate = kind != "wreck", atLock = kind == "lock";
            // Without a number the lock of the first locked crate not opened yet.
            if (atLock && a.Length == 3) { a = new[] { a[0], a[1], a[2], "locked" }; }
            if (a.Length < 4 || (crate ? DevWorld.CrateNumber(DevWorld.CrateList(), a[3]) < 0 : !int.TryParse(a[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out n))) { error = "tp " + who + " " + kind + (atLock ? " [<n>]" : crate ? " <n>|free|locked" : " <n>"); return false; }
            Vector3 position;
            if (kind == "wreck")
            {
                var list = DevWorld.WreckList();
                n = int.Parse(a[3], CultureInfo.InvariantCulture);
                if (n < 1 || n > list.Count) { error = list.Count == 0 ? "no wrecks in the scene" : "wreck 1.." + list.Count; return false; }
                position = list[n - 1].transform.position;
                note = ", " + list[n - 1].name;
            }
            else
            {
                var list = DevWorld.CrateList();
                n = DevWorld.CrateNumber(list, a[3]);
                if (n < 1 || n > list.Count) { error = list.Count == 0 ? "no crates in the scene" : "crate 1.." + list.Count; return false; }
                position = list[n - 1].Transform.position;
                note = ", " + list[n - 1].Transform.name;
                if (atLock)
                {
                    // Out from the crate's middle through its padlock, so the player faces the lock's side.
                    padLock lockOn = list[n - 1].Transform.GetComponentInChildren(typeof(padLock)) as padLock;
                    if (who != "player" || lockOn == null) { error = "tp player lock [<n>] needs a locked crate"; return false; }
                    Vector3 outward = lockOn.transform.position - position;
                    outward.y = 0f;
                    if (outward.sqrMagnitude < 0.01f) { outward = Vector3.forward; }
                    target = lockOn.transform.position + outward.normalized * LockGap;
                    face = lockOn.transform.position;
                    note += ", at its padlock";
                    return true;
                }
            }
            Vector3 away = from - position;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) { away = Vector3.forward; }
            target = position + away.normalized * (who == "car" ? CarGap : PlayerGap);
            face = position;
            return true;
        }

        // Before the town ahead: the game spawns the destination town with the leg's last segment, at
        // the last roundabout's place 1760 units on along its heading (SpawnContinue), so the town is
        // the Hub_CitySpawn (or, home, the HomeLogic) that is not the town the player left. The car
        // stands BeforeTown units before the town's origin, heading along the town's forward. Without
        // such a town (not spawned yet) the end of the leg's last road segment
        // (SpawnContinue.continueNode) stands in for the town.
        static bool Destination(ref Vector3 target, ref Quaternion? heading, ref string note, ref string error)
        {
            RouteGenerator g = Scene.Route();
            if (g == null || !g.routeGenerated) { error = "no route is chosen (route 1)"; return false; }
            GameObject town = g.spawnedHub != null ? g.spawnedHub : g.startingEnvironment;
            Transform dest = null;
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(Hub_CitySpawn)))
            {
                Transform t = ((Hub_CitySpawn)o).transform.root;
                if (town == null || t != town.transform.root) { dest = t; }
            }
            if (dest == null)
            {
                foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(HomeLogic)))
                {
                    Transform t = ((HomeLogic)o).transform.root;
                    if (town == null || t != town.transform.root) { dest = t; }
                }
            }
            Vector3 end, dir;
            if (dest != null)
            {
                end = dest.position;
                dir = dest.forward;
                note = ", town " + dest.name + " at " + DevCommands.At(end);
            }
            else
            {
                var segments = new List<SpawnContinue>();
                foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(typeof(SpawnContinue))) { segments.Add((SpawnContinue)o); }
                if (segments.Count == 0) { error = "the leg has no road segments yet"; return false; }
                // The last segment spawned: the lowest instance id (spawn order, as "segments" lists them).
                segments.Sort((x, y) => y.GetInstanceID().CompareTo(x.GetInstanceID()));
                SpawnContinue last = segments[segments.Count - 1];
                end = last.continueNode != null ? last.continueNode.transform.position : last.transform.position;
                dir = end - last.transform.position;
                note = ", no destination town yet; end of the last of " + segments.Count + " segments " + DevCommands.At(end);
            }
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) { dir = Vector3.forward; }
            dir.Normalize();
            target = end - dir * BeforeTown;
            heading = Quaternion.LookRotation(dir, Vector3.up);
            return true;
        }
    }
}
