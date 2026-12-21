using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Hard+'s way out of a total loss (docs/game/world.md#hard-mode). Hard+ refuses the pause menu's
    // Return home, so a save whose car is complete, fuelled, and charged but no longer of use
    // (BigHardModeRules.TotalLoss) would be stuck. The player is asked when he turns the ignition key;
    // a yes returns home as the pause menu does in the other levels (mainMenu.SaveAndReturnHome:
    // everything is saved as it is, routeLevel 0, reload at home), where the garage holds the starter
    // set again. After a no a car that does not start asks again at every try; one that still starts
    // (only the engine is gone) asks again only after the player has got out, so he can drive on.
    // Started by BigHardMode.Attach.
    public class BigHardTotalLoss : MonoBehaviour
    {
        const float StandingSpeed = 0.5f;

        // The key turns to position 1 at once and back when it is let go without a start; the
        // question comes a moment later, so the turn is seen and heard first.
        const float Delay = 1f;

        readonly YesNoQuestion question = new YesNoQuestion("Total loss", "NJM_TotalLossQuestion");
        CarLogic car;
        IgnitionLogic ignition;
        float askAt = -1f;
        bool keyTurned, declined;

        void OnDestroy()
        {
            if (question.IsOpen) { question.Close(); }
        }

        void Update()
        {
            if (question.IsOpen) { question.Refresh(); return; }
            if (!BigHardMode.IsHardPlus) { return; }
            if (car == null || ignition == null)
            {
                car = Scene.LogicOf(Scene.CarObject());
                ignition = car == null || car.ignition == null ? null : car.ignition.GetComponent(typeof(IgnitionLogic)) as IgnitionLogic;
                if (ignition == null) { return; }
                keyTurned = ignition.currentPos == 1;
            }
            bool turned = ignition.currentPos == 1, turning = turned && !keyTurned;
            keyTurned = turned;
            if (!QolExtraButtons.InDriverSeat()) { declined = false; askAt = -1f; return; }
            float now = Time.realtimeSinceStartup;
            if (turning) { askAt = now + Delay; }
            if (askAt < 0f || now < askAt) { return; }
            askAt = -1f;
            bool starts;
            if (Busy() || !Standing(car) || !Lost(car, out starts) || (declined && starts)) { return; }
            // At home the starter set stands next to the car.
            if (FixReturnHome.TownOfPlayer() == 0) { return; }
            if (question.Open(BigHardModeRules.TotalLossQuestion, Answer)) { Log(Level.Info, "Total loss: asked"); }
            else { Log(Level.Warn, "Total loss: no question panel"); }
        }

        string Answer(bool yes)
        {
            question.Close();
            Log(Level.Info, "Total loss: " + (yes ? "back to Berlin" : "declined"));
            if (!yes) { declined = true; return "declined"; }
            var menu = FindObjectOfType(typeof(mainMenu)) as mainMenu;
            if (menu == null) { Log(Level.Warn, "Total loss: no mainMenu"); return "no mainMenu"; }
            menu.SaveAndReturnHome();
            return "back to Berlin";
        }

        // Another speech, book, menu, or the border check has the player.
        static bool Busy()
        {
            if (QolExtraButtons.GamePaused() || QolExtraButtons.BookInUse() || SpeechBubble.InputRestricted()) { return true; }
            RouteGenerator route = Scene.Route();
            Director director = route == null ? null : route.GetComponent(typeof(Director)) as Director;
            return director != null && director.isSatAtBorder;
        }

        static bool Standing(CarLogic car)
        {
            Rigidbody body = Scene.Body(car.transform);
            return body == null || body.velocity.magnitude < StandingSpeed;
        }

        // starts: the ignition coil and the battery still work, so only the engine is gone.
        static bool Lost(CarLogic car, out bool starts)
        {
            starts = false;
            var perf = car.GetComponent(typeof(CarPerformance)) as CarPerformance;
            if (perf == null) { return false; }
            EngineComponent engine = Part(perf.installedEngine), coil = Part(perf.installedIgnitionCoil), tank = Part(perf.installedFuelTank), battery = Part(perf.installedBattery);
            bool complete = engine != null && coil != null && tank != null && battery != null
                && perf.installedCarburettor != null && perf.installedAirFilter != null && perf.waterTankObj != null
                && perf.frontLeftTyre != null && perf.frontRightTyre != null && perf.rearLeftTyre != null && perf.rearRightTyre != null;
            if (!complete) { return false; }
            starts = coil.condition > 0f && battery.condition > 0f;
            return BigHardModeRules.TotalLoss(BigHardMode.HardLevel, true, battery.charge, tank.currentFuelAmount, engine.condition, coil.condition, battery.condition);
        }

        static EngineComponent Part(GameObject go)
        {
            return go == null ? null : go.GetComponent(typeof(EngineComponent)) as EngineComponent;
        }
    }
}
