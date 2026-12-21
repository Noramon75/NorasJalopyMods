using System.Text;
using UnityEngine;

namespace NorasJalopyMods
{
    // Debug console: "car complete" fits the starter set into a car that lacks parts or wheels, as
    // a test shortcut after a reset that leaves the Laika bare (Hard mode, Laika fan's sale).
    //
    // Every empty part slot gets a new starter part (index 1 of the car's catalogue, the part the
    // garage cabinets hold) through "car attach <part> 1" (for the water tank the save key of its
    // charges is written first when missing, see WaterCharges). Every empty hub gets a new starter road
    // tyre (tyreCatalogue[1]) the way CarPerformance.LoadTyreComponents fits a saved tyre: at the
    // hub with the side's rotation, the FrameDirt side flags, wheelInstallID, the hub occupied and
    // its collider off, the wheel collider's wheelTransform, the tyre fixed (no ObjectPickup, no hand
    // interaction, tag "Interactor"), the bolt fitted and tight, SendStatsToCarPerf. The ids the save
    // keeps are set as HoldingLogic.DropOff sets them for a fitted tyre, and the hub's bricks go
    // (DestroyFLBricks and the others). Once no hub is empty and no jack holds the car up, the car
    // is made dynamic again, as JackDown does after a wheel change. Fitted parts and wheels stay.
    internal static class DevCarComplete
    {
        static readonly string[] PartKeys = { "engine", "carburettor", "airfilter", "coil", "tank", "battery", "water" };
        static readonly string[] WheelKeys = { "fl", "fr", "rl", "rr" };

        internal static string Complete(string[] a)
        {
            if (a.Length > 1) { return DevHelp.Usage("car complete"); }
            CarLogic car = Scene.LogicOf(Scene.CarObject());
            CarPerformance perf = car == null ? null : car.GetComponent(typeof(CarPerformance)) as CarPerformance;
            if (perf == null) { return "no car"; }
            var sb = new StringBuilder();
            GameObject[] parts = { perf.installedEngine, perf.installedCarburettor, perf.installedAirFilter, perf.installedIgnitionCoil, perf.installedFuelTank, perf.installedBattery, perf.waterTankObj };
            for (int i = 0; i < PartKeys.Length; i++)
            {
                if (parts[i] != null) { continue; }
                if (PartKeys[i] == "water") { WaterCharges(perf); }
                sb.Append(sb.Length > 0 ? "\n" : "").Append(DevCar.Attach(new[] { "attach", PartKeys[i], "1" }));
            }
            for (int w = 0; w < 4; w++)
            {
                string done = Wheel(car, perf, w);
                if (done != null) { sb.Append(sb.Length > 0 ? "\n" : "").Append(done); }
            }
            Rigidbody body = Scene.Body(car.transform);
            bool allWheels = perf.frontLeftTyre != null && perf.frontRightTyre != null && perf.rearLeftTyre != null && perf.rearRightTyre != null;
            CarJack jack = car.jackInUse == null ? null : car.jackInUse.GetComponent(typeof(CarJack)) as CarJack;
            if (sb.Length > 0 && allWheels && body != null && body.isKinematic && (jack == null || !jack.isJackedUp))
            {
                body.isKinematic = false;
                sb.Append("\ncar dynamic again");
            }
            return sb.Length > 0 ? sb.ToString() : "the car has every part and wheel";
        }

        // A water tank fitted as a saved one loads its charges in EngineComponent.LoadConditionValues,
        // whose Debug.Log reads the key "waterTankWaterCharges" without checking it, so the part's Start
        // throws and stops there when the save has none (a Hard mode reset deletes it). The key gets the
        // starter tank's own charges first.
        static void WaterCharges(CarPerformance perf)
        {
            if (ES2.Exists("waterTankWaterCharges")) { return; }
            GameObject[] catalogue = perf.waterTankCatalogue;
            var tank = catalogue == null || catalogue.Length < 2 || catalogue[1] == null ? null : catalogue[1].GetComponent(typeof(EngineComponent)) as EngineComponent;
            ES2.Save(tank == null ? 0 : tank.currentWaterCharges, "waterTankWaterCharges");
        }

        // Fits a starter tyre on an empty hub; null when the hub has a tyre.
        static string Wheel(CarLogic car, CarPerformance perf, int w)
        {
            GameObject[] tyres = { perf.frontLeftTyre, perf.frontRightTyre, perf.rearLeftTyre, perf.rearRightTyre };
            if (tyres[w] != null) { return null; }
            Transform hub = DevJack.Hub(perf, w + 1);
            if (hub == null) { return WheelKeys[w] + ": no hub found"; }
            if (perf.tyreCatalogue == null || perf.tyreCatalogue.Length < 2 || perf.tyreCatalogue[1] == null) { return WheelKeys[w] + ": no starter tyre in the catalogue"; }
            var tyre = (GameObject)Object.Instantiate(perf.tyreCatalogue[1], perf.transform.position, perf.transform.rotation);
            tyre.name = perf.tyreCatalogue[1].name;
            var pickup = tyre.GetComponent(typeof(ObjectPickup)) as ObjectPickup;
            var part = tyre.GetComponent(typeof(EngineComponent)) as EngineComponent;
            if (pickup == null || part == null) { Object.Destroy(tyre); return WheelKeys[w] + ": the starter tyre has no ObjectPickup or EngineComponent"; }
            pickup.isPurchased = true;
            tyre.transform.localScale = pickup.adjustScale;
            tyre.transform.parent = hub;
            tyre.transform.localPosition = Vector3.zero;
            bool right = w == 1 || w == 3;
            tyre.transform.localEulerAngles = new Vector3(0f, right ? 180f : 0f, 0f);
            var dirt = tyre.GetComponent(typeof(FrameDirt)) as FrameDirt;
            if (dirt != null)
            {
                dirt.leftFrontTyre = w == 0;
                dirt.rightFrontTyre = w == 1;
                dirt.leftRearTyre = w == 2;
                dirt.rightRearTyre = w == 3;
                dirt.director = GameObject.FindWithTag("Director");
            }
            part.wheelInstallID = w + 1;
            pickup.isInEngine = true;
            pickup.placedAt = hub.gameObject;
            var holding = hub.GetComponent(typeof(HoldingLogic)) as HoldingLogic;
            if (holding != null) { holding.isOccupied = true; }
            if (hub.collider != null) { hub.collider.enabled = false; }
            GameObject collider = w == 0 ? car.frontLeftWheelCollider : w == 1 ? car.frontRightWheelCollider : w == 2 ? car.rearLeftWheelCollider : car.rearRightWheelCollider;
            var wheel = collider == null ? null : collider.GetComponent(typeof(WheelScriptPC)) as WheelScriptPC;
            if (wheel != null) { wheel.wheelTransform = tyre.transform; wheel.HandBrakeOn(); }
            pickup.enabled = false;
            var interactions = tyre.GetComponent(typeof(ObjectInteractions)) as ObjectInteractions;
            if (interactions != null) { interactions.handInteractive = false; }
            tyre.tag = "Interactor";
            if (part.wheelDirtTarget != null)
            {
                Renderer r = part.wheelDirtTarget.GetComponent<Renderer>();
                if (r != null) { Color c = r.material.color; c.a = 0f; r.material.color = c; }
            }
            int id = part.tyreType + 1;
            int compound = part.compoundType;
            switch (w)
            {
                case 0: perf.frontLeftTyre = tyre; perf.flTyreID = id; perf.flCompoundID = compound; car.flWheelDirt = part.wheelDirtTarget; if (perf.frontLeftBricks != null) { perf.DestroyFLBricks(); } break;
                case 1: perf.frontRightTyre = tyre; perf.frTyreID = id; perf.frCompoundID = compound; car.frWheelDirt = part.wheelDirtTarget; if (perf.frontRightBricks != null) { perf.DestroyFRBricks(); } break;
                case 2: perf.rearLeftTyre = tyre; perf.rlTyreID = id; perf.rlCompoundID = compound; car.rlWheelDirt = part.wheelDirtTarget; if (perf.rearLeftBricks != null) { perf.DestroyRLBricks(); } break;
                default: perf.rearRightTyre = tyre; perf.rrTyreID = id; perf.rrCompoundID = compound; car.rrWheelDirt = part.wheelDirtTarget; if (perf.rearRightBricks != null) { perf.DestroyRRBricks(); } break;
            }
            var bolt = part.bolt == null ? null : part.bolt.GetComponent(typeof(BoltLogic)) as BoltLogic;
            if (bolt != null)
            {
                bolt.isFitted = true;
                bolt.carBoltSide = right ? 2 : 1;
                iTween.RotateBy(part.bolt, iTween.Hash("amount", new Vector3(0f, -3f, 0f), "islocal", true, "time", 0.2f));
                iTween.MoveBy(part.bolt, iTween.Hash("amount", new Vector3(0f, 0.1f, 0f), "islocal", true, "time", 0.2f));
                bolt.isLoose = false;
                bolt.boltStateLoose = false;
            }
            tyre.SendMessage("SendStatsToCarPerf");
            return WheelKeys[w] + ": " + tyre.name + " fitted, bolt tight";
        }
    }
}
