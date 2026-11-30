using System.Collections.Generic;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Paint the whole car (docs/game/car.md). Called right after PaintCan.Update stored the
    // new ammo, which happens only on frames that actually paint. The colours the game just wrote
    // to the sprayed part are copied to every other part of its group, so the saved colours
    // (mainMenu save code, one per part) come out uniform with no change to the save. Two groups
    // that never mix: the outside (frame, bonnet, boot lid, doors, roof, headlights) and the
    // interior (floor, door and boot interiors).
    public static class QolPaintWholeCar
    {
        static bool? on;
        static GameObject carObject;

        public static void Apply(PaintCan can)
        {
            if (on == null) { on = Settings.On(ModKeys.PaintWholeCar); }
            if (!on.Value || can == null || can.target == null) { return; }
            if (carObject == null) { carObject = Scene.CarObject(); }
            if (carObject == null) { return; }
            var car = Scene.LogicOf(carObject);
            if (car == null) { return; }

            var target = can.target;
            var group = Outside(car);
            if (!Contains(group, target)) { group = Interior(car); }
            if (!Contains(group, target)) { return; }

            var source = target.GetComponent<Renderer>();
            if (source == null) { return; }
            Color color = source.material.color;
            Color spec = source.material.GetColor("_SpecColor");
            int painted = 0;
            foreach (var part in group)
            {
                if (part == null || part == target) { continue; }
                var renderer = part.GetComponent<Renderer>();
                if (renderer == null) { continue; }
                // A metallic can only changes the specular colour, as in the game.
                if (!can.isMetalic) { renderer.material.color = color; }
                renderer.material.SetColor("_SpecColor", spec);
                painted++;
            }
            // Every frame of spraying; ModLog leaves out the repeats.
            Log(Level.Info, "Paint whole car: " + painted + " more parts painted like " + target.name + (can.isMetalic ? " (metallic)" : ""));
        }

        // The sprayed object is the part itself or a child of it (a part's collider object).
        static bool Contains(List<GameObject> group, GameObject target)
        {
            return group.Contains(target) || (target.transform.parent != null && group.Contains(target.transform.parent.gameObject));
        }

        // The objects the save code stores as the paint parts Frame (the car object and its relay
        // targets), Bonnet, Trunk, LDoor, RDoor, Roof, LHLight, and RHLight. The headlights are
        // saved as paint parts of their own, so the game treats them as paintable body parts.
        static List<GameObject> Outside(CarLogic car)
        {
            var list = new List<GameObject>();
            list.Add(car.gameObject);
            var relay = car.GetComponent(typeof(paintCanRelay)) as paintCanRelay;
            if (relay != null && relay.targets != null) { list.AddRange(relay.targets); }
            AddParent(list, car.bonnetObj);
            AddParent(list, car.bootLid);
            AddParent(list, car.leftDoor);
            AddParent(list, car.rightDoor);
            list.Add(car.roof);
            list.Add(car.lHLight);
            list.Add(car.rHLight);
            return list;
        }

        static List<GameObject> Interior(CarLogic car)
        {
            return new List<GameObject> { car.carInterior, car.lDoorInterior, car.rDoorInterior, car.trunkInterior };
        }

        // Door, boot, and bonnet scripts sit on a child of the painted mesh; the replacement
        // door (rightDoor) may not exist yet.
        static void AddParent(List<GameObject> list, GameObject part)
        {
            if (part != null && part.transform.parent != null) { list.Add(part.transform.parent.gameObject); }
        }
    }
}
