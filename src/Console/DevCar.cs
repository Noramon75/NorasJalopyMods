using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace NorasJalopyMods
{
    // Debug console: the player's car. "car" prints what wear, drain, and the car mods change;
    // "car <value> [n]" reads or sets one value, so a test starts from a known state; "car engine
    // on|off" does what the ignition does around the engine flag (IgnitionLogic: CarLogic.engineOn
    // plus EngineTurnedOn / EngineTurnedOff) and turns the ignition to position 1 or 0; "car speed
    // <s>" samples the speed for s seconds.
    //
    // Where the values live (game 1.0): the parts are the CarPerformance.installed* objects (and
    // waterTankObj, the four *Tyre objects), each with an EngineComponent: condition of
    // durability, currentFuelAmount of totalFuelAmount and fuelMix on the fuel tank, charge on the
    // battery, currentWaterCharges of totalWaterCharges on the water tank. Dirt is the alpha of the
    // dirt overlays (CarLogic.*DirtObj). The speed is CarControleScript.currentSpeed (the needle
    // shows three times it), the odometer CarLogic.actualOdometer (CarControleScript.totalDistance / 32).
    internal static class DevCar
    {
        static readonly string[] PartKeys = { "engine", "carburettor", "airfilter", "coil", "tank", "battery", "water" };
        static readonly string[] TyreKeys = { "fl", "fr", "rl", "rr" };
        // The body sections a sponge wipes: the FrameDirt flag of the clicked part and the dirt
        // overlay it fades (CarLogic field), as Sponge.Action pairs them: the eight body sections, then the four tyres.
        static readonly string[] FrameKeys = { "frontFrame", "rearFrame", "leftFrontFrame", "leftDoorFrame", "leftRearFrame", "rightFrontFrame", "rightDoorFrame", "rightRearFrame", "leftFrontTyre", "leftRearTyre", "rightFrontTyre", "rightRearTyre" };
        static readonly string[] FrameOverlays = { "frntDirtObj", "rearDirtObj", "frntlsideDirtObj", "doorlsideDirtObj", "rearlsideDirtObj", "frntrsideDirtObj", "doorrsideDirtObj", "rearrsideDirtObj", "flWheelDirt", "rlWheelDirt", "frWheelDirt", "rrWheelDirt" };

        static readonly string[] PartNames = { "engine", "carburettor", "air filter", "ignition coil", "fuel tank", "battery", "water tank" };

        static readonly List<Renderer> xrayHidden = new List<Renderer>();

        // car xray on|off: every mesh of the car switched off except the steering wheel and the
        // driver figure (Laika driver), to look at the driver's hands on the wheel from any side.
        static string Xray(CarLogic car, bool on)
        {
            foreach (Renderer r in xrayHidden) { if (r != null) { r.enabled = true; } }
            int restored = xrayHidden.Count;
            xrayHidden.Clear();
            if (!on) { return "car xray off (" + restored + " meshes shown again)"; }
            Transform frame = car.transform;
            Transform holder = frame.parent != null && frame.parent.parent != null ? frame.parent.parent : frame;
            foreach (Component c in holder.GetComponentsInChildren(typeof(MeshRenderer), false))
            {
                var r = (Renderer)c;
                if (!r.enabled || Kept(r.transform, car)) { continue; }
                r.enabled = false;
                xrayHidden.Add(r);
            }
            return "car xray on: " + xrayHidden.Count + " meshes hidden (steering wheel and driver kept)";
        }

        static bool Kept(Transform t, CarLogic car)
        {
            for (Transform p = t; p != null; p = p.parent)
            {
                if ((car.steeringWheel != null && p == car.steeringWheel.transform) || p.name.StartsWith("Laika_Driver", System.StringComparison.Ordinal)) { return true; }
            }
            return false;
        }

        // Laika shop paints: the PaintCan prefabs (plain cans set the colour, pearl cans with
        // isMetalic only the specular colour). Applied to every Trabbi_CustomPaint* material of the
        // car at once with the can's final colour (the game lerps one sprayed part towards it), not
        // saved.
        static string Paint(CarLogic car, string arg)
        {
            var cans = new System.Collections.Generic.List<PaintCan>();
            foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(typeof(PaintCan)))
            {
                PaintCan pc = (PaintCan)o;
                if (pc.transform.parent == null && !cans.Exists(c => c.canColor == pc.canColor && c.isMetalic == pc.isMetalic)) { cans.Add(pc); }
            }
            cans.Sort((x, y) => x.isMetalic != y.isMetalic ? (x.isMetalic ? 1 : -1) : string.CompareOrdinal(x.name, y.name));
            if (arg == "")
            {
                // The colour of the roof (one Trabbi_CustomPaint part; the game saves each part's own).
                Renderer roof = car.roof != null ? car.roof.GetComponent<Renderer>() : null;
                if (roof == null) { return "no roof renderer"; }
                Color c = roof.material.color, spec = roof.material.GetColor("_SpecColor");
                int match = cans.FindIndex(x => x.isMetalic ? x.canColor == spec : x.canColor == c);
                return "paint of the roof: colour " + c + ", specular " + spec + (match >= 0 ? " = paint " + (match + 1) + " " + cans[match].name : "") + " (car paint list)";
            }
            if (arg.ToLowerInvariant() == "list")
            {
                var sb = new System.Text.StringBuilder(cans.Count + " paints:");
                for (int i = 0; i < cans.Count; i++) { sb.Append(' ').Append(i + 1).Append(' ').Append(cans[i].name).Append(cans[i].isMetalic ? " (pearl)" : "").Append(','); }
                return sb.ToString().TrimEnd(',');
            }
            int n;
            if (!int.TryParse(arg, NumberStyles.Integer, CultureInfo.InvariantCulture, out n) || n < 1 || n > cans.Count) { return "paint 1 to " + cans.Count + " (car paint list)"; }
            PaintCan can = cans[n - 1];
            Transform root = car.transform.root;
            int count = 0;
            var renderers = new System.Collections.Generic.List<Renderer>(root.GetComponentsInChildren<Renderer>(true));
            if (car.rightDoor != null && !car.rightDoor.transform.IsChildOf(root)) { renderers.AddRange(car.rightDoor.GetComponentsInChildren<Renderer>(true)); }
            foreach (Renderer r in renderers)
            {
                if (r.sharedMaterials.Length == 0 || r.sharedMaterial == null || !r.sharedMaterial.name.StartsWith("Trabbi_CustomPaint", StringComparison.Ordinal)) { continue; }
                Material m = r.material;
                if (can.isMetalic) { m.SetColor("_SpecColor", can.canColor); }
                else { m.color = can.canColor; m.SetColor("_SpecColor", Color.black); }
                count++;
            }
            return "paint " + n + " " + can.name + (can.isMetalic ? " (pearl)" : "") + " on " + count + " parts";
        }

        // Laika shop decals: the ExtraComponent prefabs with isCustomDecal (loaded with the scene's
        // catalogue pages). Fitted as the game fits a bought one (ExtraComponent.ActionPart2:
        // decalColour, installedDecalID = componentID, ExtraUpgrades.NewDecal with its material), so
        // the next save writes it (customDecal is installedDecalID). ExtraUpgrades.SetDecals alone is
        // only the shop's preview: it changes the material but not the id, and the save keeps 0.
        static string Sticker(CarLogic car, string arg)
        {
            ExtraUpgrades upgrades = car.GetComponent(typeof(ExtraUpgrades)) as ExtraUpgrades;
            if (upgrades == null) { return "no ExtraUpgrades on the car"; }
            var decals = new System.Collections.Generic.List<ExtraComponent>();
            foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(typeof(ExtraComponent)))
            {
                ExtraComponent ec = (ExtraComponent)o;
                if (ec.isCustomDecal && ec.material != null && ec.transform.parent == null && !decals.Exists(d => d.material == ec.material)) { decals.Add(ec); }
            }
            decals.Sort((x, y) => string.CompareOrdinal(x.name, y.name));
            if (arg == "")
            {
                return "sticker: id " + upgrades.installedDecalID + (upgrades.installedDecal != null ? ", material " + upgrades.installedDecal.name : "") + " (car sticker list)";
            }
            if (arg.ToLowerInvariant() == "list")
            {
                var sb = new System.Text.StringBuilder(decals.Count + " stickers:");
                for (int i = 0; i < decals.Count; i++) { sb.Append(' ').Append(i + 1).Append(' ').Append(decals[i].name).Append(','); }
                return sb.ToString().TrimEnd(',');
            }
            if (arg.ToLowerInvariant() == "off")
            {
                // As taking a sticker off the car in the game shows it: the decal targets get the
                // empty material the decal items carry (ExtraComponent.noDecalMaterial).
                // Not every item carries it; the decal "Empty" item's own material is the same blank.
                Material none = null;
                foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(typeof(ExtraComponent)))
                {
                    ExtraComponent ec = (ExtraComponent)o;
                    if (ec.noDecalMaterial != null) { none = ec.noDecalMaterial; break; }
                }
                if (none == null) { ExtraComponent empty = decals.Find(d => d.name.IndexOf("Empty", StringComparison.OrdinalIgnoreCase) >= 0); none = empty == null ? null : empty.material; }
                if (none == null) { return "no decal item with an empty material loaded"; }
                // As a load of customDecal 0 sets it (mainMenu: id 0, clear colour).
                upgrades.decalColour = new Color(0f, 0f, 0f, 0f);
                upgrades.installedDecalID = 0;
                upgrades.NewDecal(none);
                return "sticker off";
            }
            int n;
            if (!int.TryParse(arg, NumberStyles.Integer, CultureInfo.InvariantCulture, out n) || n < 1 || n > decals.Count) { return "sticker 1 to " + decals.Count + " (car sticker list)"; }
            ExtraComponent chosen = decals[n - 1];
            upgrades.decalColour = chosen.materialColour;
            upgrades.installedDecalID = chosen.componentID;
            upgrades.NewDecal(chosen.material);
            return "sticker " + n + " " + chosen.name + ", id " + chosen.componentID;
        }

        internal static string Run(string[] a)
        {
            CarLogic car = Scene.LogicOf(Scene.CarObject());
            if (car == null) { return "no car"; }
            CarPerformance perf = car.GetComponent(typeof(CarPerformance)) as CarPerformance;
            if (perf == null) { return "no CarPerformance"; }
            if (a.Length == 1) { return State(car, perf); }
            if (a.Length == 4 && a[1].ToLowerInvariant() == "drop") { return Drop(car, a[2], a[3]); }
            if (a.Length == 3 && a[1].ToLowerInvariant() == "xray") { return Xray(car, a[2].ToLowerInvariant() == "on"); }
            if (a.Length == 2 && a[1].ToLowerInvariant() == "physics") { return PhysicsReport(car); }
            if (a.Length >= 4 && a[1].ToLowerInvariant() == "near" && a[2].ToLowerInvariant() == "show" && a[3].ToLowerInvariant() == "follow") { return a.Length <= 5 ? DevColliders.Follow(a.Length == 5 ? a[4] : null) : DevHelp.Usage("car near"); }
            if (a.Length >= 3 && a[1].ToLowerInvariant() == "near" && a[2].ToLowerInvariant() == "show") { return NearShow(car, a.Length == 4 ? a[3] : null); }
            if (a.Length == 3 && a[1].ToLowerInvariant() == "near" && a[2].ToLowerInvariant() == "hide") { return (ColliderPaint.Clear() + DevColliders.Clear()) + " painted collider(s) cleared"; }
            if (a.Length >= 4 && a[1].ToLowerInvariant() == "near" && a[2].ToLowerInvariant() == "note") { return DevColliders.Note(string.Join(" ", a, 3, a.Length - 3)); }
            if (a.Length >= 2 && a.Length <= 3 && a[1].ToLowerInvariant() == "near") { return Near(car, a.Length == 3 ? a[2] : null); }
            if (a.Length == 3 && a[1].ToLowerInvariant() == "roll") { return Roll(car, a[2]); }
            if (a.Length == 4 && a[1].ToLowerInvariant() == "tyres") { return OneTyre(perf, a[2], a[3]); }
            if (a.Length >= 2 && a[1].ToLowerInvariant() == "sticker") { return Sticker(car, a.Length > 2 ? a[2] : ""); }
            if (a.Length >= 2 && a[1].ToLowerInvariant() == "paint") { return Paint(car, a.Length > 2 ? a[2] : ""); }
            if (a.Length == 2 && Array.IndexOf(ValueKeys, a[1].ToLowerInvariant()) >= 0) { return Value(car, perf, a[1].ToLowerInvariant()); }
            if (a.Length != 3) { return DevHelp.Usage("car"); }
            float n;
            if (!float.TryParse(a[2], NumberStyles.Float, CultureInfo.InvariantCulture, out n)) { return "not a number: " + a[2]; }
            EngineComponent tank = Component(perf.installedFuelTank);
            switch (a[1].ToLowerInvariant())
            {
                case "fuel":
                    if (tank == null) { return "no fuel tank"; }
                    tank.currentFuelAmount = Mathf.Clamp(n, 0f, tank.totalFuelAmount);
                    return "fuel " + Num(tank.currentFuelAmount) + " of " + Num(tank.totalFuelAmount);
                case "mix":
                    if (tank == null) { return "no fuel tank"; }
                    tank.fuelMix = (int)n;
                    return "fuel mix " + tank.fuelMix;
                case "water":
                    EngineComponent water = Component(perf.waterTankObj);
                    if (water == null) { return "no water tank"; }
                    water.currentWaterCharges = Mathf.Clamp((int)n, 0, water.totalWaterCharges);
                    return "water " + water.currentWaterCharges + " of " + water.totalWaterCharges;
                case "battery":
                    EngineComponent battery = Component(perf.installedBattery);
                    if (battery == null) { return "no battery"; }
                    battery.charge = n;
                    return "battery charge " + Num(battery.charge);
                case "condition":
                    int parts = 0;
                    foreach (GameObject part in Parts(perf)) { EngineComponent c = Component(part); if (c != null) { c.condition = Mathf.Min(n, c.durability); parts++; } }
                    return parts + " parts at condition " + Num(n) + " (at most their durability)";
                case "tyres":
                    // UpdateCondition, as the game's wear does: grip, wheel radius and the digital dash's tyre symbols follow.
                    foreach (GameObject tyre in Tyres(perf)) { EngineComponent c = Component(tyre); if (c != null) { c.condition = Mathf.Min(n, c.durability); c.UpdateCondition(); } }
                    return Value(car, perf, "tyres") + " (at most their durability)";
                case "dirt":
                    int overlays = SetDirt(car, Mathf.Clamp01(n));
                    return overlays + " dirt overlays at " + Num(Mathf.Clamp01(n));
                case "odometer":
                    // CarLogic.SetOdometer would read the distance back from the save; this does its
                    // other steps: the distance (32 per odometer unit), the counter, the dials.
                    CarControleScript control = Control(car);
                    if (control == null) { return "no CarControleScript"; }
                    control.totalDistance = n * 32f;
                    car.actualOdometer = (int)n;
                    foreach (GameObject dial in car.odometerDials) { if (dial != null) { Vector3 e = dial.transform.localEulerAngles; e.z = 0f; dial.transform.localEulerAngles = e; } }
                    car.SetOdometerUp(car.actualOdometer);
                    return "odometer " + car.actualOdometer + " (distance " + Num(control.totalDistance) + ")";
                default:
                    return DevHelp.Usage("car");
            }
        }

        static readonly string[] ValueKeys = { "fuel", "mix", "water", "battery", "condition", "tyres", "dirt", "odometer" };

        // "car <value>": one value as "car" shows it.
        static string Value(CarLogic car, CarPerformance perf, string key)
        {
            EngineComponent tank = Component(perf.installedFuelTank);
            var sb = new StringBuilder();
            switch (key)
            {
                case "fuel": return tank == null ? "no fuel tank" : "fuel " + Num(tank.currentFuelAmount) + " of " + Num(tank.totalFuelAmount);
                case "mix": return tank == null ? "no fuel tank" : "fuel mix " + tank.fuelMix;
                case "water":
                    EngineComponent water = Component(perf.waterTankObj);
                    return water == null ? "no water tank" : "water " + water.currentWaterCharges + " of " + water.totalWaterCharges;
                case "battery":
                    EngineComponent battery = Component(perf.installedBattery);
                    return battery == null ? "no battery" : "battery charge " + Num(battery.charge);
                case "condition":
                    GameObject[] parts = Parts(perf);
                    sb.Append("parts");
                    for (int i = 0; i < parts.Length; i++) { EngineComponent c = Component(parts[i]); sb.Append(i == 0 ? " " : ", ").Append(PartNames[i]).Append(' ').Append(c != null ? Num(c.condition) + "/" + Num(c.durability) : "-"); }
                    return sb.ToString();
                case "tyres":
                    GameObject[] tyres = Tyres(perf);
                    sb.Append("tyres");
                    for (int i = 0; i < tyres.Length; i++) { EngineComponent c = Component(tyres[i]); sb.Append(i == 0 ? " " : ", ").Append(TyreKeys[i]).Append(' ').Append(c != null ? Num(c.condition) + "/" + Num(c.durability) : "-"); }
                    return sb.ToString();
                case "dirt":
                    return "dirt " + Num(Dirt(car)) + ", wheel dirt " + Alpha(car.flWheelDirt) + "/" + Alpha(car.frWheelDirt) + "/" + Alpha(car.rlWheelDirt) + "/" + Alpha(car.rrWheelDirt);
                default:
                    CarControleScript control = Control(car);
                    return "odometer " + car.actualOdometer + (control != null ? " (distance " + Num(control.totalDistance) + ")" : "");
            }
        }

        // "car tyres <n> <fl|fr|rl|rr>": one tyre's condition as the wear sets it, so that only that wheel's
        // grip is updated (CarPerformance.UpdateGrip).
        static string OneTyre(CarPerformance perf, string value, string wheel)
        {
            float n;
            if (!float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out n)) { return "not a number: " + value; }
            int i = System.Array.IndexOf(new[] { "fl", "fr", "rl", "rr" }, wheel.ToLowerInvariant());
            if (i < 0) { return DevHelp.Usage("car"); }
            EngineComponent c = Component(Tyres(perf)[i]);
            if (c == null) { return "no tyre " + wheel; }
            c.condition = Mathf.Min(n, c.durability);
            c.UpdateCondition();
            return "tyre " + wheel.ToLowerInvariant() + " at condition " + Num(c.condition);
        }

        static string State(CarLogic car, CarPerformance perf)
        {
            var sb = new StringBuilder();
            CarControleScript control = Control(car);
            Rigidbody body = Scene.Body(car.transform);
            sb.Append("engine ").Append(car.engineOn ? "on" : "off")
                .Append(", key ").Append(KeyInserted(car) ? "in the ignition" : "not in the ignition")
                .Append(", speed ").Append(control != null ? Num(control.currentSpeed) : "-")
                .Append(", odometer ").Append(car.actualOdometer)
                .Append(control != null ? ", distance " + Num(control.totalDistance) : "");
            EngineComponent tank = Component(perf.installedFuelTank);
            EngineComponent battery = Component(perf.installedBattery);
            EngineComponent water = Component(perf.waterTankObj);
            sb.Append("\nfuel ").Append(tank != null ? Num(tank.currentFuelAmount) + " of " + Num(tank.totalFuelAmount) + ", mix " + tank.fuelMix : "-")
                .Append(", battery ").Append(battery != null ? Num(battery.charge) : "-")
                .Append(", water ").Append(water != null ? water.currentWaterCharges + " of " + water.totalWaterCharges : "-");
            sb.Append("\nparts");
            GameObject[] parts = Parts(perf);
            for (int i = 0; i < parts.Length; i++)
            {
                EngineComponent c = Component(parts[i]);
                sb.Append(i == 0 ? " " : ", ").Append(PartNames[i]).Append(' ').Append(c != null ? Num(c.condition) + "/" + Num(c.durability) : "-");
            }
            sb.Append("\ntyres");
            string[] wheels = { "fl", "fr", "rl", "rr" };
            GameObject[] tyres = Tyres(perf);
            for (int i = 0; i < tyres.Length; i++)
            {
                EngineComponent c = Component(tyres[i]);
                sb.Append(i == 0 ? " " : ", ").Append(wheels[i]).Append(' ').Append(c != null ? Num(c.condition) + "/" + Num(c.durability) : "-");
            }
            sb.Append("\ndoors ").Append(Open(car.leftDoor)).Append('/').Append(Open(car.rightDoor))
                .Append(", boot ").Append(Open(car.bootLid))
                .Append(", bonnet ").Append(car.bonnetOpen ? "open" : car.bonnetPopped ? "popped" : "shut")
                .Append(", dirt ").Append(Num(Dirt(car)))
                .Append(", wheel dirt ").Append(Alpha(car.flWheelDirt)).Append('/').Append(Alpha(car.frWheelDirt)).Append('/').Append(Alpha(car.rlWheelDirt)).Append('/').Append(Alpha(car.rrWheelDirt))
                .Append(", glass cracks ").Append(Cracks(car))
                .Append(", weight ").Append(perf.totalCarWeight).Append(" (boot ").Append(perf.carBootWeight).Append(", extras ").Append(perf.carExtrasWeight).Append(')')
                .Append(body != null ? ", mass " + Num(body.mass) : "");
            sb.Append("\nexhaust ").Append(Exhaust(car)).Append(", ground ").Append(car.ridingThroughDirt ? "dirt" : car.ridingThroughGrass ? "grass" : "road").Append(", dust ").Append(Dust(car));
            return sb.ToString();
        }

        // "use <part>": a held repair item acts on a part of the car as the game's click on that part
        // does with the item in the first hand slot (DragRigidbody.Update). The console takes the held
        // item that fits (the tyre repair kit for a tyre, else a repair kit or the tool rack spanner)
        // and first moves it into the first slot as the game's hand keys do (Swap2With1, Swap3With1):
        // a used-up kit's RepairKit.Destroy empties the first slot, whatever it holds. a repair kit or tyre repair kit gets
        // RepairKit.Action, the tool rack spanner ToolRackAction, each only below the limit the
        // click checks (durability, or durability x level for the rack). The repair itself runs as
        // the kit's animation; "car" shows the result a moment later.
        internal static string Use(string[] a)
        {
            if (a.Length != 2) { return DevHelp.Usage("player use"); }
            CarLogic car = Scene.LogicOf(Scene.CarObject());
            CarPerformance perf = car == null ? null : car.GetComponent(typeof(CarPerformance)) as CarPerformance;
            if (perf == null) { return "no car"; }
            int frame = Array.FindIndex(FrameKeys, k => string.Equals(k, a[1], StringComparison.OrdinalIgnoreCase));
            if (frame >= 0) { return Wipe(car, frame); }
            string key = a[1].ToLowerInvariant();
            int i = Array.IndexOf(PartKeys, key);
            int t = Array.IndexOf(TyreKeys, key);
            GameObject part = i >= 0 ? Parts(perf)[i] : t >= 0 ? Tyres(perf)[t] : null;
            if (i < 0 && t < 0) { return DevHelp.Usage("player use"); }
            EngineComponent c = Component(part);
            if (c == null) { return "no " + key + " installed"; }
            DragRigidbody hands = PlayerHands.Get();
            if (hands == null) { return "no hands"; }
            GameObject held = null;
            RepairKit kit = null;
            GameObject[] slots = PlayerHands.Held(hands);
            int slot = -1;
            for (int s = 0; s < slots.Length && kit == null; s++)
            {
                RepairKit k = slots[s] == null ? null : slots[s].GetComponent(typeof(RepairKit)) as RepairKit;
                if (k != null && k.isTyreRepairKit == (t >= 0)) { held = slots[s]; kit = k; slot = s; }
            }
            if (kit == null) { return "no " + (t >= 0 ? "tyre repair kit" : "repair kit or tool rack spanner") + " in the hands"; }
            if (slot == 1) { hands.Swap2With1(); }
            if (slot == 2) { hands.Swap3With1(); }
            string before = key + " " + Num(c.condition) + "/" + Num(c.durability) + ", " + held.name + " used " + Num(kit.spannerDamageLvl);
            if (kit.isToolRack)
            {
                if (c.condition >= c.durability * kit.spannerDamageLvl) { kit.ToolRackUnAction(part); return "tool rack: " + before + ", nothing to repair (the click's limit)"; }
                kit.ToolRackAction(part);
                return "tool rack on " + before;
            }
            if (c.condition >= c.durability) { return before + ": at its durability, the click does nothing"; }
            kit.Action(part);
            return held.name + " on " + before;
        }

        // A sponge wipe as the click does it: the player's aim (the sponge's ObjectInteractions.target)
        // on the body section's FrameDirt part, then Sponge.Action. It wipes while the sponge has
        // uses (cleanness) and the section has dirt; each wipe counts for the cleaning achievement
        // (CarLogic.cleanedTimes, saved; from 50 on every wipe unlocks it), so the console refuses the
        // wipe that would reach 50. Beyond 50 the game has unlocked it already.
        static string Wipe(CarLogic car, int frame)
        {
            if (car.cleanedTimes == 49) { return "not wiped: the car was cleaned 49 times, the next wipe would unlock the cleaning achievement (50)"; }
            DragRigidbody hands = PlayerHands.Get();
            GameObject held = hands == null ? null : hands.isHolding1;
            Sponge sponge = held == null ? null : held.GetComponent(typeof(Sponge)) as Sponge;
            if (sponge == null) { return "no sponge in the first hand slot"; }
            ObjectInteractions aim = held.GetComponent(typeof(ObjectInteractions)) as ObjectInteractions;
            if (aim == null) { return "the sponge has no ObjectInteractions"; }
            FrameDirt part = null;
            CarPerformance perf = car.GetComponent(typeof(CarPerformance)) as CarPerformance;
            if (frame >= 8 && perf != null)
            {
                // A tyre section is the FrameDirt of the tyre fitted at that position (spare tyres in
                // the boot carry the same flags), whatever flag it holds: the player aims at the tyre.
                int tyre = frame == 8 ? 0 : frame == 9 ? 2 : frame == 10 ? 1 : 3;
                GameObject fitted = Tyres(perf)[tyre];
                part = fitted == null ? null : fitted.GetComponent(typeof(FrameDirt)) as FrameDirt;
            }
            else
            {
                foreach (FrameDirt d in car.transform.root.GetComponentsInChildren<FrameDirt>(true))
                {
                    FieldInfo flag = typeof(FrameDirt).GetField(FrameKeys[frame]);
                    if (flag != null && (bool)flag.GetValue(d)) { part = d; break; }
                }
            }
            if (part == null) { return "no FrameDirt part for " + FrameKeys[frame]; }
            GameObject overlay = typeof(CarLogic).GetField(FrameOverlays[frame]).GetValue(car) as GameObject;
            string before = FrameKeys[frame] + " dirt " + (overlay != null && overlay.renderer != null ? Num(overlay.renderer.material.color.a) : "-") + ", sponge uses " + sponge.cleanness + ", cleaned " + car.cleanedTimes + " times";
            aim.target = part.gameObject;
            sponge.Action();
            return "sponge on " + part.name + ": " + before + " before (car shows the result a moment later)";
        }

        // "car drop <height> <spin>": the car lifted by height units and let fall, rolling at spin
        // radians per second about its forward axis (as after leaving a ramp at an angle); its tilt
        // (angle between its up axis and the world's) is sampled every 0.1 s for 1.5 s.
        static string Drop(CarLogic car, string height, string spin)
        {
            Rigidbody body = Scene.Body(car.transform);
            if (body == null) { return "no car body"; }
            float h, s;
            if (!float.TryParse(height, NumberStyles.Float, CultureInfo.InvariantCulture, out h) || !float.TryParse(spin, NumberStyles.Float, CultureInfo.InvariantCulture, out s)) { return DevHelp.Usage("car"); }
            if (DevConsole.Instance == null) { return "no console object"; }
            body.velocity = Vector3.zero;
            body.position += Vector3.up * h;
            body.transform.position = body.position;
            body.angularVelocity = body.transform.forward * s;
            DevConsole.Instance.StartCoroutine(SampleTilt(body));
            return "car lifted " + Num(h) + " units, rolling at " + Num(s) + " rad/s";
        }

        // "car physics": what decides how easily the car rolls over: the body's mass, centre of mass
        // and inertia, each wheel collider's place (in the body's space), radius, suspension, and
        // friction, and the anti-roll bars (Antiroll_Bar) below the body.
        static string PhysicsReport(CarLogic car)
        {
            Rigidbody body = Scene.Body(car.transform);
            if (body == null) { return "no car body"; }
            var sb = new StringBuilder();
            sb.Append("body ").Append(body.name).Append(", mass ").Append(Num(body.mass)).Append(", centre of mass ").Append(body.centerOfMass.ToString("F3"))
              .Append(", inertia ").Append(body.inertiaTensor.ToString("F0")).Append(" rotated ").Append(body.inertiaTensorRotation.eulerAngles.ToString("F0"))
              .Append(", drag ").Append(Num(body.drag)).Append(", angular drag ").Append(Num(body.angularDrag)).Append(", max angular velocity ").Append(Num(body.maxAngularVelocity));
            foreach (WheelCollider w in body.GetComponentsInChildren(typeof(WheelCollider), true))
            {
                Vector3 at = body.transform.InverseTransformPoint(w.transform.TransformPoint(w.center));
                JointSpring spring = w.suspensionSpring;
                WheelFrictionCurve side = w.sidewaysFriction, fwd = w.forwardFriction;
                sb.Append("\nwheel ").Append(w.name).Append(" at ").Append(at.ToString("F3")).Append(", radius ").Append(Num(w.radius)).Append(", mass ").Append(Num(w.mass))
                  .Append(", suspension ").Append(Num(w.suspensionDistance)).Append(" spring ").Append(Num(spring.spring)).Append(" damper ").Append(Num(spring.damper)).Append(" target ").Append(Num(spring.targetPosition))
                  .Append(", sideways ext ").Append(Num(side.extremumSlip)).Append('/').Append(Num(side.extremumValue)).Append(" asym ").Append(Num(side.asymptoteSlip)).Append('/').Append(Num(side.asymptoteValue)).Append(" stiff ").Append(Num(side.stiffness))
                  .Append(", forward stiff ").Append(Num(fwd.stiffness)).Append(", grounded ").Append(w.isGrounded).Append(w.enabled ? "" : ", disabled");
            }
            Component[] bars = body.GetComponentsInChildren(typeof(Antiroll_Bar), true);
            foreach (Antiroll_Bar bar in bars)
            {
                sb.Append("\nanti-roll bar on ").Append(bar.name).Append(": ").Append(bar.WheelL != null ? bar.WheelL.name : "-").Append(" / ").Append(bar.WheelR != null ? bar.WheelR.name : "-")
                  .Append(", force ").Append(Num(bar.AntiRoll)).Append(bar.enabled ? "" : ", disabled");
            }
            if (bars.Length == 0) { sb.Append("\nno anti-roll bar"); }
            return sb.ToString();
        }

        // "car near [radius]": the solid colliders (no triggers) within radius units (default 15, at
        // most 100) of the car's body, nearest first, at most NearLimit: the distance from the
        // body's centre to the collider's bounds, its type and size, whether its object draws
        // anything (an enabled renderer on the same object; "invisible" otherwise), a rigidbody
        // (AI cars, items), its layer, and its path below the scene root. The car's own colliders
        // and the mods' own objects are left out. For walls that stop the car without being seen.
        const float NearDefault = 15f, NearMax = 100f;
        const int NearLimit = 30;

        static string Near(CarLogic car, string arg)
        {
            float radius = NearDefault;
            if (arg != null && (!float.TryParse(arg, NumberStyles.Float, CultureInfo.InvariantCulture, out radius) || radius <= 0f || radius > NearMax))
            {
                return "car near [radius]: radius above 0 and at most " + Num(NearMax);
            }
            Rigidbody body = Scene.Body(car.transform);
            if (body == null) { return "no car body"; }
            Transform carRoot = body.transform.root;
            Vector3 at = body.worldCenterOfMass;
            var found = new List<KeyValuePair<float, Collider>>();
            foreach (Collider c in Physics.OverlapSphere(at, radius))
            {
                if (c == null || c.isTrigger || c.transform.root == carRoot) { continue; }
                if (c.transform.root.name.StartsWith("NorasJalopyMods", StringComparison.Ordinal)) { continue; }
                found.Add(new KeyValuePair<float, Collider>(Vector3.Distance(at, c.ClosestPointOnBounds(at)), c));
            }
            found.Sort((x, y) => x.Key.CompareTo(y.Key));
            var sb = new StringBuilder();
            sb.Append(found.Count).Append(" solid collider(s) within ").Append(Num(radius)).Append(" of the car at ").Append(at.ToString("F1"));
            for (int i = 0; i < found.Count && i < NearLimit; i++)
            {
                Collider c = found[i].Value;
                Renderer r = c.GetComponent(typeof(Renderer)) as Renderer;
                bool drawn = r != null && r.enabled;
                Vector3 size = c.bounds.size;
                sb.Append("\n").Append(Num(found[i].Key)).Append(": ").Append(c.GetType().Name)
                  .Append(" ").Append(size.ToString("F1"))
                  .Append(drawn ? ", drawn" : ", invisible")
                  .Append(c.attachedRigidbody != null ? ", rigidbody " + c.attachedRigidbody.name : "")
                  .Append(", layer ").Append(LayerMask.LayerToName(c.gameObject.layer))
                  .Append(", ").Append(Path(c.transform));
            }
            if (found.Count > NearLimit) { sb.Append("\n... ").Append(found.Count - NearLimit).Append(" more"); }
            return sb.ToString();
        }

        // "car near show [radius]": the invisible solid box colliders within radius (default 40)
        // painted translucent red (ColliderPaint); "car near hide" removes the paint.
        static string NearShow(CarLogic car, string arg)
        {
            float radius = 40f;
            if (arg != null && (!float.TryParse(arg, NumberStyles.Float, CultureInfo.InvariantCulture, out radius) || radius <= 0f || radius > NearMax))
            {
                return "car near show [radius]: radius above 0 and at most " + Num(NearMax);
            }
            Rigidbody body = Scene.Body(car.transform);
            if (body == null) { return "no car body"; }
            int n = ColliderPaint.Paint(null, body.worldCenterOfMass, radius);
            return n + " invisible solid box collider(s) within " + Num(radius) + " painted red (car near hide removes the paint)";
        }

        static string Path(Transform t)
        {
            string path = t.name;
            for (Transform p = t.parent; p != null; p = p.parent) { path = p.name + "/" + path; }
            return path;
        }

        // "car roll <seconds>": every 0.1 s the car's speed, its roll (degrees about its forward axis,
        // positive: leaning to its right) and pitch, and how many wheels touch the ground; then the
        // largest roll and the fewest grounded wheels. For tipping tests while keys are held.
        static string Roll(CarLogic car, string seconds)
        {
            Rigidbody body = Scene.Body(car.transform);
            if (body == null) { return "no car body"; }
            float s;
            if (!float.TryParse(seconds, NumberStyles.Float, CultureInfo.InvariantCulture, out s) || s <= 0f || s > 120f) { return DevHelp.Usage("car"); }
            if (DevConsole.Instance == null) { return "no console object"; }
            DevConsole.Instance.StartCoroutine(SampleRoll(body, s));
            return "car roll: sampling for " + Num(s) + " s";
        }

        static System.Collections.IEnumerator SampleRoll(Rigidbody body, float seconds)
        {
            Component[] wheels = body.GetComponentsInChildren(typeof(WheelCollider), false);
            var sb = new StringBuilder("roll samples (t s: km/h roll pitch grounded):");
            float start = Time.realtimeSinceStartup, maxRoll = 0f, atMax = 0f;
            int fewest = wheels.Length;
            while (Time.realtimeSinceStartup - start < seconds && body != null)
            {
                Transform t = body.transform;
                float roll = Mathf.Asin(Mathf.Clamp(-Vector3.Dot(t.right, Vector3.up), -1f, 1f)) * Mathf.Rad2Deg;
                if (Vector3.Dot(t.up, Vector3.up) < 0f) { roll = roll >= 0f ? 180f - roll : -180f - roll; }
                float pitch = Mathf.Asin(Mathf.Clamp(Vector3.Dot(t.forward, Vector3.up), -1f, 1f)) * Mathf.Rad2Deg;
                int grounded = 0;
                foreach (WheelCollider w in wheels) { if (w.isGrounded) { grounded++; } }
                float at = Time.realtimeSinceStartup - start;
                if (Mathf.Abs(roll) > Mathf.Abs(maxRoll)) { maxRoll = roll; atMax = at; }
                if (grounded < fewest) { fewest = grounded; }
                sb.Append(' ').Append(at.ToString("0.0", CultureInfo.InvariantCulture)).Append(':').Append((body.velocity.magnitude * 3.6f).ToString("0", CultureInfo.InvariantCulture))
                  .Append('/').Append(roll.ToString("0.0", CultureInfo.InvariantCulture)).Append('/').Append(pitch.ToString("0", CultureInfo.InvariantCulture)).Append('/').Append(grounded);
                yield return new WaitForSeconds(0.1f);
            }
            sb.Append("\nroll: largest ").Append(maxRoll.ToString("0.0", CultureInfo.InvariantCulture)).Append(" degrees at ").Append(atMax.ToString("0.0", CultureInfo.InvariantCulture))
              .Append(" s, fewest grounded wheels ").Append(fewest).Append(" of ").Append(wheels.Length);
            DevConsole.Instance.Report(sb.ToString());
        }

        static System.Collections.IEnumerator SampleTilt(Rigidbody body)
        {
            var sb = new StringBuilder("tilt samples (degrees):");
            float end = Time.realtimeSinceStartup + 1.5f;
            while (Time.realtimeSinceStartup < end && body != null)
            {
                sb.Append(' ').Append(Vector3.Angle(body.transform.up, Vector3.up).ToString("0", CultureInfo.InvariantCulture));
                yield return new WaitForSeconds(0.1f);
            }
            DevConsole.Instance.Report(sb.ToString());
        }

        internal static string Engine(string[] a)
        {
            CarLogic car = Scene.LogicOf(Scene.CarObject());
            if (car == null) { return "no car"; }
            string what = a.Length > 1 ? a[1].ToLowerInvariant() : "";
            if (what == "on")
            {
                if (car.engineOn) { return "the engine runs already"; }
                car.engineOn = true;
                car.StartCoroutine(car.EngineTurnedOn());
                TurnIgnition(car, 1);
                return "engine on, ignition in position 1";
            }
            if (what == "off")
            {
                if (!car.engineOn) { return "the engine is off already"; }
                car.engineOn = false;
                car.EngineTurnedOff();
                TurnIgnition(car, 0);
                return "engine off, ignition in position 0";
            }
            return DevHelp.Usage("car engine");
        }

        // "detach <part>" and "attach <part> [id|list]": a part out of the car and into it, as the game
        // does it, without the player's hands.
        //
        // Detach does what ObjectPickup.RemoveFromEngine does once the struggle is over: EngineDamageNone
        // for the engine, isInEngine = false, EngineComponent.RemoveStatsFromCarPerf (the stats, the weight,
        // the CarPerformance reference; for the engine EngineRemoved, which stops a running engine), then
        // what ObjectPickup.PickUp does to the holder (HoldingLogic.isOccupied = false,
        // StopFunctionalLogic) and its collider on again (as CarPerformance.LoadEngineComponents leaves an
        // empty holder). The part is put down loose in front of the player.
        //
        // Attach does what CarPerformance.LoadEngineComponents does for a saved part: the part at the
        // holder (local position and rotation zero), isInEngine = true, placedAt = holder, the holder
        // occupied with its collider off, then SendStatsToCarPerf. The id is the index into the car's
        // catalogue of that part (CarPerformance.engineCatalogue, ...), the number the save keeps as
        // engineLoadID, carburettorLoadID, ...; without an id the part last detached goes back.
        internal static string Detach(string[] a)
        {
            if (a.Length > 1 && Array.IndexOf(ExtraKeys, a[1].ToLowerInvariant()) >= 0) { return DetachExtra(a[1].ToLowerInvariant()); }
            CarPerformance perf;
            int i;
            string error = PartArgument(a, "car detach", out perf, out i);
            if (error != null) { return error; }
            GameObject part = Parts(perf)[i];
            if (part == null) { return "no " + PartNames[i] + " installed"; }
            ObjectPickup pickup = part.GetComponent(typeof(ObjectPickup)) as ObjectPickup;
            EngineComponent component = Component(part);
            if (pickup == null || component == null) { return PartNames[i] + " " + part.name + " has no ObjectPickup or EngineComponent"; }
            GameObject holder = pickup.placedAt != null ? pickup.placedAt : (part.transform.parent != null ? part.transform.parent.gameObject : null);
            CarLogic car = perf.GetComponent(typeof(CarLogic)) as CarLogic;
            bool running = car != null && car.engineOn;
            if (i == 0) { perf.gameObject.SendMessage("EngineDamageNone", SendMessageOptions.DontRequireReceiver); }
            pickup.isInEngine = false;
            component.RemoveStatsFromCarPerf();
            HoldingLogic holding = holder == null ? null : holder.GetComponent(typeof(HoldingLogic)) as HoldingLogic;
            if (holding != null)
            {
                holding.isOccupied = false;
                holding.StopFunctionalLogic();
                if (holder.collider != null) { holder.collider.enabled = true; }
                holders[i] = holder;
            }
            pickup.placedAt = null;
            part.transform.parent = null;
            Camera cam = Camera.main;
            if (cam != null) { part.transform.position = cam.transform.position + cam.transform.forward * 2f - Vector3.up * 0.5f; }
            foreach (Collider c in part.GetComponents<Collider>()) { c.isTrigger = false; c.enabled = true; }
            if (part.rigidbody == null) { part.AddComponent(typeof(Rigidbody)); }
            part.rigidbody.isKinematic = false;
            part.rigidbody.useGravity = true;
            detached[i] = part;
            return PartNames[i] + " " + part.name + " detached" + (i == 0 && running ? " (the engine ran: EngineRemoved stops it)" : "")
                + "; " + (Parts(perf)[i] == null ? "the car has none now" : "the car still names " + Parts(perf)[i].name)
                + (holding == null ? "; no holder found" : "");
        }

        internal static string Attach(string[] a)
        {
            if (a.Length == 2 && a[1].ToLowerInvariant() == "list") { return AttachList(); }
            if (a.Length > 1 && Array.IndexOf(ExtraKeys, a[1].ToLowerInvariant()) >= 0) { return AttachExtra(a[1].ToLowerInvariant(), a.Length > 2 ? a[2] : ""); }
            CarPerformance perf;
            int i;
            string error = PartArgument(a, "car attach", out perf, out i);
            if (error != null) { return error; }
            GameObject[] catalogue = Catalogue(perf, i);
            string arg = a.Length > 2 ? a[2].ToLowerInvariant() : "";
            if (arg == "list") { return CatalogueList(perf, i, catalogue); }
            if (Parts(perf)[i] != null) { return "a " + PartNames[i] + " is installed (" + Installed(perf, i) + "); car detach it first"; }
            GameObject holder = Holder(perf, i);
            if (holder == null) { return "no free holder for the " + PartNames[i] + " found"; }
            if (arg == "held") { return AttachHeld(perf, i, holder); }
            GameObject part;
            if (arg == "")
            {
                part = detached[i];
                if (part == null) { return "no " + PartNames[i] + " was detached; car attach " + PartKeys[i] + " <id> (car attach " + PartKeys[i] + " list)"; }
            }
            else
            {
                int id;
                if (!int.TryParse(arg, NumberStyles.Integer, CultureInfo.InvariantCulture, out id) || catalogue == null || id < 0 || id >= catalogue.Length || catalogue[id] == null)
                {
                    return "id 0.." + (catalogue == null ? -1 : catalogue.Length - 1) + " (car attach " + PartKeys[i] + " list)";
                }
                part = (GameObject)UnityEngine.Object.Instantiate(catalogue[id], holder.transform.position, holder.transform.rotation);
                part.name = catalogue[id].name;
                if (!part.activeSelf) { part.SetActive(true); }
            }
            ObjectPickup pickup = part.GetComponent(typeof(ObjectPickup)) as ObjectPickup;
            if (pickup == null || Component(part) == null) { return part.name + " has no ObjectPickup or EngineComponent"; }
            // A part made from the catalogue was never on a shelf: as "give" does, it counts as bought.
            pickup.isPurchased = true;
            if (part.rigidbody != null) { part.rigidbody.isKinematic = true; part.rigidbody.useGravity = false; }
            part.transform.parent = holder.transform;
            part.transform.localPosition = Vector3.zero;
            part.transform.localEulerAngles = Vector3.zero;
            foreach (Collider c in part.GetComponents<Collider>()) { c.isTrigger = true; }
            pickup.isInEngine = true;
            pickup.placedAt = holder;
            HoldingLogic holding = holder.GetComponent(typeof(HoldingLogic)) as HoldingLogic;
            if (holding != null) { holding.isOccupied = true; }
            if (holder.collider != null) { holder.collider.enabled = false; }
            // SendStatsToCarPerf is a coroutine that waits a frame; it sets installed<Part> and the stats.
            part.SendMessage("SendStatsToCarPerf");
            detached[i] = null;
            return PartNames[i] + " " + part.name + " attached at " + holder.name;
        }

        // The player's click on the free holder with the part in the hand: DragRigidbody.Update's branch
        // for a collider tagged "Dropoff", with its conditions (the holder's collider, which the held
        // part switches on, and the part's name).
        static string AttachHeld(CarPerformance perf, int i, GameObject holder)
        {
            DragRigidbody hands = PlayerHands.Get();
            if (hands == null) { return "no hands"; }
            HoldingLogic holding = holder.GetComponent(typeof(HoldingLogic)) as HoldingLogic;
            if (holding == null) { return holder.name + " has no HoldingLogic"; }
            GameObject[] held = PlayerHands.Held(hands);
            int slot = -1;
            for (int s = 0; s < held.Length && slot < 0; s++)
            {
                if (held[s] != null && (holding.targetObject == held[s] || holding.targetObjectStringName == held[s].name)) { slot = s; }
            }
            if (slot < 0) { return "no part for " + holder.name + " in the hands (it takes " + holding.targetObjectStringName + ")"; }
            if (holder.collider == null || !holder.collider.enabled) { return holder.name + " cannot be clicked (its collider is off)"; }
            if (hands.droppingOff || hands.pickingUp) { return "the hands are still busy"; }
            if (slot == 1) { hands.Swap2With1(); }
            if (slot == 2) { hands.Swap3With1(); }
            iTween.Stop(held[slot]);
            hands.StartCoroutine(holding.targetObject == held[slot] ? hands.DropOffCheck2(holder) : hands.DropOffCheck(holder));
            return "fitting " + held[slot].name + " as " + PartNames[i] + " at " + holder.name;
        }

        // The Laika shop's extras by ExtraComponent.componentID: 0 roof rack, 1 bull bar, 2 mud
        // guards, 3 digital dash, 4 light rack, 5 to 7 the tool rack's three levels.
        static readonly string[] ExtraKeys = { "roofrack", "bullbar", "mudguards", "dash", "lightrack", "toolrack" };

        // Fitting does what ExtraComponent.ActionPart2 does once the bought extra's box is opened:
        // ExtraUpgrades.RoofRackFitted (and the others) with the item's weight (EngineComponent.weight
        // of the extra's prefab), which shows the extra on the car (ExtraReceiver.Action), adds the
        // weight to CarPerformance, and sets the installed flag the save keeps. The tool rack takes a
        // level 1 to 3 (ToolRackFitted; a higher level upgrades a fitted rack).
        static string AttachExtra(string key, string arg)
        {
            ExtraUpgrades up;
            CarPerformance perf;
            string error = Extras(out up, out perf);
            if (error != null) { return error; }
            int level = 1;
            if (key == "toolrack" && arg != "" && (!int.TryParse(arg, NumberStyles.Integer, CultureInfo.InvariantCulture, out level) || level < 1 || level > 3)) { return "tool rack level 1 to 3"; }
            if (key != "toolrack" && arg != "") { return DevHelp.Usage("car attach"); }
            int id = key == "toolrack" ? 4 + level : Array.IndexOf(ExtraKeys, key);
            if (key == "toolrack" ? up.toolRackLevel >= level : ExtraInstalled(up, key)) { return key + " is fitted already" + (key == "toolrack" ? " (level " + up.toolRackLevel + ")" : ""); }
            int weight = ExtraWeight(id);
            switch (key)
            {
                case "roofrack": up.RoofRackFitted(weight); break;
                case "bullbar": up.BullBarFitted(weight); break;
                case "mudguards": up.MudGuardsFitted(weight); break;
                case "dash": up.DigitalDashFitted(weight); break;
                case "lightrack": up.LightRackFitted(weight); break;
                default: up.ToolRackFitted(weight, level); break;
            }
            return key + " fitted" + (key == "toolrack" ? " at level " + level : "") + ", weight " + weight + "; extras weight " + perf.carExtrasWeight + ", car " + perf.totalCarWeight;
        }

        // The game has no removal of a fitted extra. Taking one off undoes what fitting did where
        // that can be undone: the extra's object hidden (ExtraReceiver.extraComponent), the weight
        // taken off, the installed flag cleared. The glow meshes fitting destroyed stay gone (a later
        // fit in the game shows no glow). Not for the mud guards: fitting swaps the wheels' mud meshes
        // and keeps no originals. The roof rack only when nothing lies on it. No item is put down.
        static string DetachExtra(string key)
        {
            ExtraUpgrades up;
            CarPerformance perf;
            string error = Extras(out up, out perf);
            if (error != null) { return error; }
            if (key == "mudguards") { return "the mud guards cannot be taken off: fitting swaps the wheels' mud meshes and keeps no originals"; }
            if (!ExtraInstalled(up, key)) { return "no " + key + " fitted"; }
            CarLogic car = perf.GetComponent(typeof(CarLogic)) as CarLogic;
            if (key == "roofrack" && car != null && car.roofInventory != null && car.roofInventory.GetComponentsInChildren<ObjectPickup>().Length > 0) { return "items lie on the roof rack; take them off first (item remove roof ...)"; }
            GameObject receiver = key == "roofrack" ? up.roofRack : key == "bullbar" ? up.bullBar : key == "dash" ? up.dashUI : key == "lightrack" ? up.lightRack : up.toolRack;
            ExtraReceiver r = receiver == null ? null : receiver.GetComponent(typeof(ExtraReceiver)) as ExtraReceiver;
            if (r == null || r.extraComponent == null) { return "no ExtraReceiver with an extra for " + key; }
            r.extraComponent.SetActive(false);
            int weight;
            switch (key)
            {
                case "roofrack": weight = up.roofRackWeight; up.roofRackInstalled = false; up.roofRackWeight = 0; break;
                case "bullbar": weight = up.bullBarWeight; up.bullBarInstalled = false; up.bullBarWeight = 0; break;
                case "dash": weight = up.dashUIWeight; up.dashUIInstalled = false; up.dashUIWeight = 0; break;
                case "lightrack": weight = up.lightRackWeight; up.lightRackInstalled = false; up.lightRackWeight = 0; break;
                default: weight = up.toolRackWeight; up.toolRackInstalled = false; up.toolRackLevel = 0; up.toolRackWeight = 0; break;
            }
            perf.carExtrasWeight -= weight;
            perf.totalCarWeight -= weight;
            return key + " taken off, weight " + weight + "; extras weight " + perf.carExtrasWeight + ", car " + perf.totalCarWeight;
        }

        static string Extras(out ExtraUpgrades up, out CarPerformance perf)
        {
            CarLogic car = Scene.LogicOf(Scene.CarObject());
            up = car == null ? null : car.GetComponent(typeof(ExtraUpgrades)) as ExtraUpgrades;
            perf = car == null ? null : car.GetComponent(typeof(CarPerformance)) as CarPerformance;
            return car == null ? "no car" : up == null || perf == null ? "no ExtraUpgrades or CarPerformance on the car" : null;
        }

        static bool ExtraInstalled(ExtraUpgrades up, string key)
        {
            switch (key)
            {
                case "roofrack": return up.roofRackInstalled;
                case "bullbar": return up.bullBarInstalled;
                case "mudguards": return up.mudGuardsInstalled;
                case "dash": return up.dashUIInstalled;
                case "lightrack": return up.lightRackInstalled;
                default: return up.toolRackInstalled;
            }
        }

        // The weight of the extra item with that componentID (a loaded prefab or item), else 0.
        static int ExtraWeight(int id)
        {
            foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(typeof(ExtraComponent)))
            {
                ExtraComponent ec = (ExtraComponent)o;
                if (ec.isCustomDecal || ec.componentID != id) { continue; }
                EngineComponent c = ec.GetComponent(typeof(EngineComponent)) as EngineComponent;
                if (c != null) { return (int)c.weight; }
            }
            return 0;
        }

        // "car attach list": the parts with what is installed, and the extras with fitted or not.
        static string AttachList()
        {
            ExtraUpgrades up;
            CarPerformance perf;
            string error = Extras(out up, out perf);
            if (error != null) { return error; }
            var sb = new StringBuilder("parts (car attach <part> list for the ids):");
            for (int i = 0; i < PartKeys.Length; i++) { sb.Append(i == 0 ? " " : ", ").Append(PartKeys[i]).Append(' ').Append(Parts(perf)[i] == null ? "none" : Installed(perf, i)); }
            sb.Append("\nextras:");
            for (int i = 0; i < ExtraKeys.Length; i++)
            {
                sb.Append(i == 0 ? " " : ", ").Append(ExtraKeys[i]).Append(' ').Append(ExtraInstalled(up, ExtraKeys[i]) ? "fitted" : "-");
                if (ExtraKeys[i] == "toolrack" && up.toolRackInstalled) { sb.Append(" level ").Append(up.toolRackLevel); }
            }
            return sb.ToString();
        }

        static string PartArgument(string[] a, string command, out CarPerformance perf, out int i)
        {
            perf = null;
            i = a.Length > 1 ? Array.IndexOf(PartKeys, a[1].ToLowerInvariant()) : -1;
            if (i < 0) { return DevHelp.Usage(command); }
            CarLogic car = Scene.LogicOf(Scene.CarObject());
            perf = car == null ? null : car.GetComponent(typeof(CarPerformance)) as CarPerformance;
            return perf == null ? "no car" : null;
        }

        // The installed part with its id. ObjectPickup.Start renames a part to its kind (engineString:
        // "Battery", "EngineBlock"), so the variant shows only in the id SendStatsToCarPerf keeps.
        static string Installed(CarPerformance perf, int i)
        {
            int[] ids = { perf.engineLoadID, perf.carburettorLoadID, perf.airFilterLoadID, perf.ignitionCoilLoadID, perf.fuelTankLoadID, perf.batteryLoadID, perf.waterTankLoadID };
            return Parts(perf)[i].name + ", id " + ids[i];
        }

        // The car's catalogue of a part, in the order of PartKeys.
        static GameObject[] Catalogue(CarPerformance perf, int i)
        {
            switch (i)
            {
                case 0: return perf.engineCatalogue;
                case 1: return perf.carburettorCatalogue;
                case 2: return perf.airFilterCatalogue;
                case 3: return perf.ignitionCoilCatalogue;
                case 4: return perf.fuelTankCatalogue;
                case 5: return perf.batteryCatalogue;
                default: return perf.waterTankCatalogue;
            }
        }

        static string CatalogueList(CarPerformance perf, int i, GameObject[] catalogue)
        {
            if (catalogue == null || catalogue.Length == 0) { return "no " + PartNames[i] + " catalogue"; }
            var sb = new StringBuilder(PartNames[i] + " ids (installed: " + (Parts(perf)[i] == null ? "none" : Installed(perf, i)) + "):");
            for (int k = 0; k < catalogue.Length; k++) { sb.Append(k % 6 == 0 ? "\n" : ", ").Append(k).Append(' ').Append(catalogue[k] == null ? "-" : catalogue[k].name); }
            GameObject holder = Holder(perf, i);
            sb.Append("\nholder ").Append(holder == null ? "not found" : holder.name);
            return sb.ToString();
        }

        // The holder of a part: the parent of the installed part, else the one a detach left. A part
        // the player took out by hand left no record here: then the free engine holder of the car whose
        // target name (HoldingLogic.targetObjectStringName, the name of the item it takes) matches the
        // catalogue's parts.
        static GameObject Holder(CarPerformance perf, int i)
        {
            GameObject part = Parts(perf)[i];
            if (part != null && part.transform.parent != null) { return holders[i] = part.transform.parent.gameObject; }
            if (holders[i] != null) { return holders[i]; }
            GameObject[] catalogue = Catalogue(perf, i);
            if (catalogue == null) { return null; }
            foreach (HoldingLogic h in perf.transform.root.GetComponentsInChildren<HoldingLogic>(true))
            {
                if (!h.isEngineDropOff || h.gateDropOff || h.isOccupied || string.IsNullOrEmpty(h.targetObjectStringName)) { continue; }
                foreach (GameObject c in catalogue)
                {
                    if (c != null && (c.name == h.targetObjectStringName || c.name.StartsWith(h.targetObjectStringName + "_", StringComparison.Ordinal))) { return holders[i] = h.gameObject; }
                }
            }
            return null;
        }

        // The holder and the loose part of the last detach, per part (order of PartKeys).
        static readonly GameObject[] holders = new GameObject[7];
        static readonly GameObject[] detached = new GameObject[7];

        // Samples the speed every half second for the given time (log and dev-output.txt).
        internal static string Speed(string[] a)
        {
            CarLogic car = Scene.LogicOf(Scene.CarObject());
            CarControleScript control = car == null ? null : Control(car);
            if (control == null) { return "no car"; }
            float seconds = a.Length > 1 ? float.Parse(a[1], NumberStyles.Float, CultureInfo.InvariantCulture) : 5f;
            if (DevConsole.Instance == null) { return "no console object"; }
            DevConsole.Instance.StartCoroutine(Sample(control, seconds));
            return "sampling the speed for " + Num(seconds) + " s";
        }

        static System.Collections.IEnumerator Sample(CarControleScript control, float seconds)
        {
            var sb = new StringBuilder("speed samples:");
            float end = Time.realtimeSinceStartup + seconds;
            float max = 0f;
            while (Time.realtimeSinceStartup < end && control != null)
            {
                sb.Append(' ').Append(Num(control.currentSpeed));
                max = Mathf.Max(max, control.currentSpeed);
                yield return new WaitForSeconds(0.5f);
            }
            sb.Append(" (max ").Append(Num(max)).Append(')');
            DevConsole.Instance.Report(sb.ToString());
        }

        internal static CarControleScript Control(CarLogic car)
        {
            // CarControleScript sits on FrameHolder (Frame < TweenHolder < FrameHolder).
            Transform holder = car.transform.parent != null ? car.transform.parent.parent : null;
            return holder == null ? null : holder.GetComponent(typeof(CarControleScript)) as CarControleScript;
        }

        static GameObject[] Parts(CarPerformance perf)
        {
            return new[] { perf.installedEngine, perf.installedCarburettor, perf.installedAirFilter, perf.installedIgnitionCoil, perf.installedFuelTank, perf.installedBattery, perf.waterTankObj };
        }

        static GameObject[] Tyres(CarPerformance perf)
        {
            return new[] { perf.frontLeftTyre, perf.frontRightTyre, perf.rearLeftTyre, perf.rearRightTyre };
        }

        static EngineComponent Component(GameObject part)
        {
            return part == null ? null : part.GetComponent(typeof(EngineComponent)) as EngineComponent;
        }

        // The ignition turned to a position as the key turns it (IgnitionLogic.currentPos, the lock
        // at positionRotation[pos], the inserted key's own turn): the fuel gauge shows the tank only
        // in position 1 (CarPerformance.Update sets its needle to 0 otherwise), and a click on the
        // ignition in position 1 stops the engine as after a real start; the digital dash shows the
        // parts' state (ExtraUpgrades.IgnitionCheckAllUI) or goes dark (IgnitionAllUIOff).
        static void TurnIgnition(CarLogic car, int pos)
        {
            // The digital dash checks every part when the key turns (IgnitionLogic: start and turn back).
            ExtraUpgrades dash = car.GetComponent(typeof(ExtraUpgrades)) as ExtraUpgrades;
            if (dash != null) { if (pos == 1) { dash.IgnitionCheckAllUI(); } else { dash.IgnitionAllUIOff(); } }
            IgnitionLogic ignition = car.ignition == null ? null : car.ignition.GetComponent(typeof(IgnitionLogic)) as IgnitionLogic;
            if (ignition == null) { return; }
            ignition.currentPos = pos;
            Transform lockTurn = ignition.transform.parent;
            if (lockTurn != null && ignition.positionRotation != null && ignition.positionRotation.Length > pos)
            {
                lockTurn.localRotation = Quaternion.Euler(ignition.positionRotation[pos]);
            }
            keyJangle key = ignition.keyObject == null ? null : ignition.keyObject.GetComponent(typeof(keyJangle)) as keyJangle;
            if (key != null && KeyInserted(car)) { if (pos == 1) { key.IgnitionOn(); } else { key.IgnitionOff(); } }
        }

        // The key counts while an ObjectPickup lies at the ignition's drop-off point (child 1 of
        // the ignition's parent), as IgnitionLogic.Trigger tests it.
        static bool KeyInserted(CarLogic car)
        {
            Transform parent = car.ignition == null ? null : car.ignition.transform.parent;
            if (parent == null || parent.childCount < 2) { return false; }
            return parent.GetChild(1).GetComponentInChildren(typeof(ObjectPickup)) != null;
        }

        // A door, boot lid, or similar part: its script's bool "open" or "isOpen".
        static string Open(GameObject part)
        {
            if (part == null) { return "-"; }
            foreach (MonoBehaviour b in part.GetComponents<MonoBehaviour>())
            {
                if (b == null) { continue; }
                foreach (string name in new[] { "open", "isOpen" })
                {
                    FieldInfo f = b.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (f != null && f.FieldType == typeof(bool)) { return (bool)f.GetValue(b) ? "open" : "shut"; }
                }
            }
            return "?";
        }

        // CarLogic.exhaust (the exhaust smoke, active while the engine runs) and how many of its
        // renderers draw (Car particles removed switches them off).
        static string Exhaust(CarLogic car)
        {
            if (car.exhaust == null) { return "-"; }
            int on = 0, all = 0;
            foreach (Renderer r in car.exhaust.GetComponentsInChildren<Renderer>(true)) { all++; if (r.enabled) { on++; } }
            return (car.exhaust.activeInHierarchy ? "active" : "inactive") + ", " + on + " of " + all + " renderers on";
        }

        // The wheels' mud and grass smoke (SkiddingScript.skidMudSmoke / skidGrassSmoke, started on dirt
        // and grass above speed 10): how many play.
        static string Dust(CarLogic car)
        {
            Transform holder = car.transform.parent != null && car.transform.parent.parent != null ? car.transform.parent.parent : car.transform;
            int mud = 0, grass = 0, wheels = 0;
            foreach (SkiddingScript s in holder.GetComponentsInChildren<SkiddingScript>(true))
            {
                wheels++;
                ParticleSystem m = s.skidMudSmoke == null ? null : s.skidMudSmoke.GetComponent<ParticleSystem>();
                ParticleSystem g = s.skidGrassSmoke == null ? null : s.skidGrassSmoke.GetComponent<ParticleSystem>();
                if (m != null && m.isPlaying) { mud++; }
                if (g != null && g.isPlaying) { grass++; }
            }
            return "mud " + mud + ", grass " + grass + " of " + wheels + " wheels playing";
        }

        static GameObject[] DirtObjects(CarLogic car)
        {
            return new[] { car.frntDirtObj, car.rearDirtObj, car.frntlsideDirtObj, car.doorlsideDirtObj, car.rearlsideDirtObj, car.frntrsideDirtObj, car.doorrsideDirtObj, car.rearrsideDirtObj };
        }

        // The mean alpha of the dirt overlays.
        static float Dirt(CarLogic car)
        {
            float sum = 0f;
            int n = 0;
            foreach (GameObject o in DirtObjects(car))
            {
                if (o == null || o.renderer == null) { continue; }
                sum += o.renderer.material.color.a;
                n++;
            }
            return n == 0 ? 0f : sum / n;
        }

        // The alpha of one wheel's dirt overlay (CarLogic.flWheelDirt and so on), "-" without one.
        // The strongest of the six glass damage overlays (CarLogic.damageTarget), alpha 0 to 1.
        static string Cracks(CarLogic car)
        {
            float max = 0f;
            int seen = 0;
            if (car.damageTarget != null)
            {
                foreach (GameObject o in car.damageTarget)
                {
                    if (o == null || o.renderer == null) { continue; }
                    seen++;
                    max = Math.Max(max, o.renderer.material.color.a);
                }
            }
            return seen == 0 ? "-" : Num(max);
        }

        static string Alpha(GameObject o)
        {
            return o == null || o.renderer == null ? "-" : Num(o.renderer.material.color.a);
        }

        static int SetDirt(CarLogic car, float alpha)
        {
            int n = 0;
            foreach (GameObject o in DirtObjects(car))
            {
                if (o == null || o.renderer == null) { continue; }
                Color c = o.renderer.material.color;
                c.a = alpha;
                o.renderer.material.color = c;
                n++;
            }
            return n;
        }

        static string Num(float v)
        {
            return v.ToString("0.##", CultureInfo.InvariantCulture);
        }
    }
}
