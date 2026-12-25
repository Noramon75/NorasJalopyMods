using System;
using System.Collections.Generic;
using UnityEngine;
using static NorasJalopyMods.ModLog;
using KeyChange = NorasJalopyMods.EcoLaikaFanRules.KeyChange;
using KeyOp = NorasJalopyMods.EcoLaikaFanRules.KeyOp;

namespace NorasJalopyMods
{
    // Restart story (docs/game/uncle.md#restart-story): once the uncle's story is finished, the pause
    // menu's entry (AutoStoryRestartMenu) starts it again in Berlin, and the points of the finished
    // stories on Hard and Hard+ buy what the player takes along and permanent upgrades. No switch. This file does the
    // restart, shows the message, and puts the permanent upgrades on.
    public static class AutoStoryRestart
    {
        // From SceneStart.Attach.
        public static void Attach(RouteGenerator rg)
        {
            if (rg == null || rg.GetComponent(typeof(StoryRestartHint)) != null) { return; }
            rg.gameObject.AddComponent(typeof(StoryRestartHint));
            AutoStoryRestartRules.Upgrades owned = Owned();
            if (owned.Encode() == 0) { return; }
            var fitter = rg.gameObject.AddComponent(typeof(StoryUpgradeFitter)) as StoryUpgradeFitter;
            if (fitter != null) { fitter.Generator = rg; fitter.Owned = owned; }
        }

        internal static bool Available { get { return AutoStoryVignettes.StoryFinished; } }

        // The permanent upgrades of the difficulty played, none on Normal.
        internal static AutoStoryRestartRules.Upgrades Owned()
        {
            return AutoStoryRestartRules.Upgrades.Decode(Load(AutoStoryRestartRules.UpgradeKeys, BigHardMode.HardLevel));
        }

        // The money a run on Hard (1) or Hard+ (2) starts with, with the upgrades bought there.
        internal static int StartMoney(int level)
        {
            return AutoStoryRestartRules.StartMoney(level, AutoStoryRestartRules.Upgrades.Decode(Load(AutoStoryRestartRules.UpgradeKeys, level)));
        }

        static int Load(string[] keys, int level)
        {
            int index = AutoStoryRestartRules.KeyIndex(level);
            return index < 0 ? 0 : Load(keys[index]);
        }

        static int Load(string key) { return ES2.Exists(key) ? ES2.Load<int>(key) : 0; }

        // The save's counts and the car as it is. names: per engine part what is fitted, in the
        // game's language (null without a part).
        internal static AutoStoryRestartRules.State Read(string[] names)
        {
            var state = new AutoStoryRestartRules.State
            {
                Level = BigHardMode.HardLevel,
                Finished = AutoStoryVignettes.Counts()[AutoStoryVignettesRules.IndexOf(BigHardMode.HardLevel)],
                Used = Load(AutoStoryRestartRules.UsedKeys, BigHardMode.HardLevel),
                Owned = Owned(),
            };
            GameObject car = Scene.CarObject();
            CarPerformance perf = car != null ? car.GetComponent(typeof(CarPerformance)) as CarPerformance : null;
            ExtraUpgrades up = car != null ? car.GetComponent(typeof(ExtraUpgrades)) as ExtraUpgrades : null;
            if (perf == null || up == null) { return state; }
            // The order of EcoLaikaFanRules.PartSlots.
            GameObject[] parts = { perf.installedEngine, perf.installedIgnitionCoil, perf.installedFuelTank, perf.installedCarburettor, perf.installedAirFilter, perf.waterTankObj, perf.installedBattery };
            for (int i = 0; i < parts.Length; i++)
            {
                EngineComponent part = parts[i] == null ? null : parts[i].GetComponent(typeof(EngineComponent)) as EngineComponent;
                state.Fitted[i] = part != null;
                if (part != null && names != null) { names[i] = Language.Get(part.componentHeader, "Inspector_UI"); }
            }
            bool[] extras = { up.roofRackInstalled, up.bullBarInstalled, up.mudGuardsInstalled, up.dashUIInstalled, up.lightRackInstalled, up.toolRackInstalled };
            for (int i = 0; i < extras.Length; i++) { state.Fitted[AutoStoryRestartRules.FirstExtra + i] = extras[i]; }
            state.RackLevel = up.toolRackInstalled ? up.toolRackLevel : 0;
            return state;
        }

        // Saves at home as the pause menu's "Return home" does, then rewrites the entries before the
        // scene loads again: Application.LoadLevel, which the game's save calls, acts at the frame's
        // end. Returns why nothing was restarted, or null.
        internal static string Execute(mainMenu menu, bool[] picked)
        {
            if (!Available) { return "The story is not finished."; }
            AutoStoryRestartRules.State state = Read(null);
            if (!AutoStoryRestartRules.Valid(state, picked)) { return "This selection is not possible."; }
            try { menu.SaveAndReturnHome(); }
            catch (Exception e)
            {
                Log(Level.Error, "story restart: save: " + e);
                return "The game could not be saved.";
            }
            int failed = 0, storages = 0;
            if (AutoStoryRestartRules.EmptiesStorage(state.Level)) { storages = BigHardMode.ResetInventory(ref failed); }
            List<KeyChange> changes = AutoStoryRestartRules.Changes(state, picked);
            foreach (KeyChange k in changes)
            {
                try
                {
                    if (k.Op == KeyOp.Int) { ES2.Save(k.Value, k.Key); }
                    else if (k.Op == KeyOp.Bool) { ES2.Save(k.Value != 0, k.Key); }
                    else if (ES2.Exists(k.Key)) { ES2.Delete(k.Key); }
                }
                catch (Exception e) { failed++; Log(Level.Error, "story restart: key " + k.Key + ": " + e.Message); }
            }
            try { EcoLaikaFan.ClearSales(); }
            catch (Exception e) { failed++; Log(Level.Error, "story restart: the fan's sales: " + e.Message); }
            Log(Level.Info, "story restart: restart " + state.Finished + " on level " + state.Level + ", " + AutoStoryRestartRules.Cost(picked) + " of " + state.Points + " points spent, upgrades "
                + AutoStoryRestartRules.After(state, picked).Encode() + ", " + changes.Count + " save keys, " + storages + " home storages kept, " + failed + " failed");
            return null;
        }
    }

    // On the RouteGenerator object: the message that the story can be restarted, once per load of a
    // finished story and once after its end, when the player has been free for a while.
    public class StoryRestartHint : MonoBehaviour
    {
        const float FreeSeconds = 5f;
        const float ShownSeconds = 10f;
        mainMenu menu;
        float free;

        void Update()
        {
            if (!AutoStoryRestart.Available) { return; }
            if (menu == null) { menu = UnityEngine.Object.FindObjectOfType(typeof(mainMenu)) as mainMenu; }
            if (menu == null || !menu.hasWokenUp || menu.isPaused != 0 || menu.restrictPause) { free = 0f; return; }
            free += Time.deltaTime;
            if (free < FreeSeconds) { return; }
            MessageOverlay.AddNote(AutoStoryRestartRules.Hint, Time.realtimeSinceStartup, ShownSeconds);
            Log(Level.Debug, "story restart: message shown");
            Destroy(this);
        }
    }

    // On the RouteGenerator object: the permanent upgrades. The extras once, after the game has fitted
    // the saved ones (mainMenu.Start); the starter tyres in each start area (the scene's own, and the
    // one spawned when the player drives home).
    public class StoryUpgradeFitter : MonoBehaviour
    {
        // The weights of the extras' prefabs (EngineComponent.weight).
        const int DashWeight = 6;
        const int RackWeight = 7;
        const int RoofWeight = 7;
        // CarPerformance.tyreCatalogue: the road tyre, then three places on per compound.
        const int RoadTyre = 1;
        const int CompoundStep = 3;

        internal RouteGenerator Generator;
        internal AutoStoryRestartRules.Upgrades Owned;
        readonly HashSet<int> handled = new HashSet<int>();
        bool fitted;
        float next;

        void Update()
        {
            if (Time.time < next) { return; }
            next = Time.time + 1f;
            GameObject car = Scene.CarObject();
            if (car == null) { return; }
            if (!fitted)
            {
                fitted = true;
                try { FitExtras(car.GetComponent(typeof(ExtraUpgrades)) as ExtraUpgrades); }
                catch (Exception e) { Log(Level.Error, "story upgrades: extras: " + e); }
            }
            if (Owned.Tyres <= 0) { Destroy(this); return; }
            // A start area exists only at home and on the leg from Dresden (route level 0 or 1).
            if (Generator != null && Generator.routeLevel > 1) { return; }
            foreach (HomeLogic home in Scene.Homes())
            {
                if (home == null) { continue; }
                Transform root = home.transform.root;
                if (handled.Contains(root.gameObject.GetInstanceID())) { continue; }
                Transform storage = root.Find("LaikaStartBuilding/SpareTyresFuelStorage");
                if (storage == null) { continue; }
                handled.Add(root.gameObject.GetInstanceID());
                try { SwapTyres(storage, car.GetComponent(typeof(CarPerformance)) as CarPerformance); }
                catch (Exception e) { Log(Level.Error, "story upgrades: tyres: " + e); }
            }
        }

        void FitExtras(ExtraUpgrades up)
        {
            if (up == null) { return; }
            if (Owned.HasDash && !up.dashUIInstalled)
            {
                up.DigitalDashFitted(DashWeight);
                Log(Level.Info, "story upgrades: digital dash fitted");
            }
            if (Owned.HasRoof && !up.roofRackInstalled)
            {
                up.RoofRackFitted(RoofWeight);
                Log(Level.Info, "story upgrades: roof rack fitted");
            }
            if (Owned.Rack <= 0 || (up.toolRackInstalled && up.toolRackLevel >= Owned.Rack)) { return; }
            if (up.toolRackInstalled) { up.ToolRackFitted(RackWeight, Owned.Rack); }
            else { up.ToolRackLoad(RackWeight, Owned.Rack); }
            Log(Level.Info, "story upgrades: tool rack level " + Owned.Rack + " fitted");
        }

        // The starter tyres are road tyres with the soft compound. The other compounds' prefabs
        // differ only in the values copied here and in the mesh of the compound's mark; what they sell
        // for stays the starter tyre's.
        void SwapTyres(Transform storage, CarPerformance perf)
        {
            int index = RoadTyre + CompoundStep * Owned.Tyres;
            if (perf == null || perf.tyreCatalogue == null || index >= perf.tyreCatalogue.Length || perf.tyreCatalogue[index] == null) { return; }
            GameObject prefab = perf.tyreCatalogue[index];
            EngineComponent model = prefab.GetComponent(typeof(EngineComponent)) as EngineComponent;
            ObjectPickup modelPickup = prefab.GetComponent(typeof(ObjectPickup)) as ObjectPickup;
            if (model == null || modelPickup == null) { return; }
            int swapped = 0;
            foreach (Component c in storage.GetComponentsInChildren(typeof(EngineComponent), true))
            {
                EngineComponent tyre = (EngineComponent)c;
                ObjectPickup pickup = tyre.GetComponent(typeof(ObjectPickup)) as ObjectPickup;
                if (pickup == null || tyre.roadGrip <= 0f || tyre.tyreType != model.tyreType || tyre.compoundType != 1) { continue; }
                tyre.compoundType = model.compoundType;
                tyre.roadGrip = model.roadGrip;
                tyre.wetGrip = model.wetGrip;
                tyre.offRoadGrip = model.offRoadGrip;
                tyre.puristCheck = false;
                pickup.objectID = modelPickup.objectID;
                MeshFilter mark = Mark(tyre), modelMark = Mark(model);
                if (mark != null && modelMark != null) { mark.sharedMesh = modelMark.sharedMesh; }
                swapped++;
            }
            Log(Level.Info, "story upgrades: " + swapped + " starter tyres have compound " + model.compoundType);
        }

        static MeshFilter Mark(EngineComponent tyre)
        {
            return tyre.compoundTarget == null ? null : tyre.compoundTarget.GetComponent(typeof(MeshFilter)) as MeshFilter;
        }
    }
}
