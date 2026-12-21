using System;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Headlights repaired (QoL > Car), docs/game/car.md. Two flaws of the old car in game 1.0:
    // - The object that holds all four light sources (FR_LightCap, the parent of LFlight, RFLight,
    //   LRLight, RRLight) is also a half-transparent glass cap (material TestMat_Glass_Diamond)
    //   that sits in front of the left headlight only. With the headlights on both lenses get the
    //   glowing material Glass_LightOn, but behind the cap the left one looks grey.
    // - Each switch-on flickers the right front light (RFLight) for a random 0 to 4.1 s
    //   (CarLogic.FlickerLight), also with the game's option against flickering lights (see Fix:
    //   Flickering lights option for the headlight).
    // The mod hides the cap's mesh (its renderer only; the light sources below it stay), so both
    // lenses look alike; the game's headlights and hazard lights and the indicators of
    // Key bindings extended (HelperIndicators) switch the two lenses as before, each on its own side. Switched
    // off, the cap comes back. The flicker value goes through Flicker, which keeps the light on;
    // the game's random numbers are drawn as without the mod.
    public static class QolHeadlightRepair
    {
        internal static readonly ModSwitch on = new ModSwitch(ModKeys.HeadlightRepair);
        const string GameScene = "Scn2_CheckpointBravo";

        // From SceneStart.Attach (start of RouteGenerator.Start), before the Mini Laika, which
        // leaves out hidden parts and so copies the car as the mod shows it.
        internal static void Attach()
        {
            if (Application.loadedLevelName != GameScene) { return; }
            GameObject car = Scene.CarObject();
            CarLogic logic = Scene.LogicOf(car);
            if (logic == null) { Log(Level.Warn, "Headlights: no car found"); return; }
            if (car.GetComponent(typeof(HeadlightRepairer)) != null) { return; }
            HeadlightRepairer repairer = car.AddComponent(typeof(HeadlightRepairer)) as HeadlightRepairer;
            repairer.Init(logic);
        }

        // After "ldfld randomizer" in CarLogic.FlickerLight ("if (randomizer == 0) light off").
        public static int Flicker(int randomizer)
        {
            return QolHeadlightRepairRules.Randomizer(on.On, randomizer);
        }
    }

    // On the car (Frame): hides the cap while the mod is on, shows it while it is off.
    public class HeadlightRepairer : MonoBehaviour
    {
        Renderer cap;
        bool hidden;

        internal void Init(CarLogic car)
        {
            Transform parent = car.lightFrontLHeadlight == null ? null : car.lightFrontLHeadlight.transform.parent;
            cap = parent == null ? null : parent.GetComponent(typeof(MeshRenderer)) as Renderer;
            if (cap == null) { Log(Level.Warn, "Headlights: the cap in front of the left headlight was not found"); return; }
            Sync();
        }

        void Update() { Sync(); }

        void Sync()
        {
            if (cap == null || QolHeadlightRepair.on.On == hidden) { return; }
            try
            {
                hidden = !hidden;
                cap.enabled = !hidden;
                Log(Level.Info, hidden ? "Headlights: cap " + cap.name + " in front of the left headlight hidden" : "Headlights: cap " + cap.name + " shown again");
            }
            catch (Exception e)
            {
                cap = null;
                Log(Level.Error, "Headlights: " + e.Message);
            }
        }
    }
}
