using System;
using System.Globalization;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace NorasJalopyMods
{
    // Debug console: the player's car. "car" prints what wear, drain, and the car mods change;
    // "car <value> <n>" sets one value, so a test starts from a known state; "engine on|off" does
    // what the ignition does around the engine flag (IgnitionLogic: CarLogic.engineOn plus
    // EngineTurnedOn / EngineTurnedOff); "speed <s>" samples the speed for s seconds.
    //
    // Where the values live (game 1.0): the parts are the CarPerformance.installed* objects (and
    // waterTankObj, the four *Tyre objects), each with an EngineComponent: condition of
    // durability, currentFuelAmount of totalFuelAmount and fuelMix on the fuel tank, charge on the
    // battery, currentWaterCharges of totalWaterCharges on the water tank. Dirt is the alpha of the
    // dirt overlays (CarLogic.*DirtObj). The speed is CarControleScript.currentSpeed (the needle
    // shows three times it), the odometer CarLogic.actualOdometer (CarControleScript.totalDistance / 32).
    internal static class DevCar
    {
        internal const string Usage = "car | car fuel|mix|water|battery|condition|tyres|dirt|odometer <n> | engine on|off | speed <s>";

        static readonly string[] PartNames = { "engine", "carburettor", "air filter", "ignition coil", "fuel tank", "battery", "water tank" };

        internal static string Run(string[] a)
        {
            CarLogic car = Scene.LogicOf(Scene.CarObject());
            if (car == null) { return "no car"; }
            CarPerformance perf = car.GetComponent(typeof(CarPerformance)) as CarPerformance;
            if (perf == null) { return "no CarPerformance"; }
            if (a.Length == 1) { return State(car, perf); }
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
                    int tyres = 0;
                    foreach (GameObject tyre in Tyres(perf)) { EngineComponent c = Component(tyre); if (c != null) { c.condition = Mathf.Min(n, c.durability); tyres++; } }
                    return tyres + " tyres at condition " + Num(n);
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
                .Append(", weight ").Append(perf.totalCarWeight).Append(" (boot ").Append(perf.carBootWeight).Append(", extras ").Append(perf.carExtrasWeight).Append(')')
                .Append(body != null ? ", mass " + Num(body.mass) : "");
            return sb.ToString();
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
                return "engine on";
            }
            if (what == "off")
            {
                if (!car.engineOn) { return "the engine is off already"; }
                car.engineOn = false;
                car.EngineTurnedOff();
                return "engine off";
            }
            return DevHelp.Usage("engine");
        }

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
