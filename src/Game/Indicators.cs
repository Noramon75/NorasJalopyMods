using UnityEngine;

namespace NorasJalopyMods
{
    // Indicators of Extra key bindings (user's decision, 2026-11-28): Jalopy has no turn signals.
    // The hazard lights blink all four lamps (CarLogic.HazardLights: lamps on 0.5 s, off 0.5 s); an
    // indicator blinks the lamps of one side only, front and rear, the same way, without the
    // hazard's click sound. Its key switches it on and off; the other side's key moves the blinking
    // over. The hazard lights take over: while they are on, the keys do nothing, and switching them
    // on stops the indicator. The hook is a prefix in HazardsLogic.Update (the dashboard's hazard
    // button exists once, in the player's car), so the blinking goes on when the player gets out,
    // like the hazard lights. Not saved: after loading a game the indicator is off.
    // Sides by CarLogic's fields: frontLHeadlight/rearLHeadlight (FL_HeadLight, L_RearLight) are on
    // the side of the driver's seat and the driver's door (L_Seat, L_Door), the left side.
    public static class Indicators
    {
        const float Half = 0.5f;   // CarLogic.HazardLights, game 1.0

        static CarLogic car;
        static int side;           // -1 left, 1 right, 0 off
        static float started;
        static bool lit;

        public static void Tick(HazardsLogic hazards)
        {
            try
            {
                if (car == null) { side = 0; }   // a new scene (loaded game) destroys the car
                bool left = ExtraButtons.Pressed("IndicatorLeft");
                bool right = !left && ExtraButtons.Pressed("IndicatorRight");
                if ((left || right) && ExtraButtons.OwnCar(hazards)) { Press(hazards, left ? -1 : 1); }
                if (side != 0) { Blink(); }
            }
            catch (System.Exception e) { Settings.Log("indicators: " + e.Message); side = 0; }
        }

        static void Press(HazardsLogic hazards, int pressed)
        {
            CarLogic c = hazards.carLogic == null ? null : hazards.carLogic.GetComponent(typeof(CarLogic)) as CarLogic;
            if (c == null) { return; }
            string name = pressed < 0 ? "left" : "right";
            if (c.hazardLightsOn) { Messages.Show("ExtraButtons.IndicatorRefused", "Extra buttons: " + name + " indicator not switched, the hazard lights are on"); return; }
            if (side == pressed)
            {
                Stop();
                Messages.Show("ExtraButtons.IndicatorOff", "Extra buttons: " + name + " indicator off");
                return;
            }
            if (!Powered(c)) { Messages.Show("ExtraButtons.IndicatorRefused", "Extra buttons: " + name + " indicator not switched, no battery power"); return; }
            if (side != 0) { Stop(); }
            car = c;
            side = pressed;
            started = Time.time;
            lit = false;
            Messages.Show("ExtraButtons.IndicatorOn", "Extra buttons: " + name + " indicator on");
        }

        // The hazard button's conditions (HazardsLogic.Trigger and Update): a battery is installed,
        // it has charge or the engine runs, and it is not broken.
        static bool Powered(CarLogic c)
        {
            var performance = c.GetComponent(typeof(CarPerformance)) as CarPerformance;
            if (performance == null || performance.installedBattery == null) { return false; }
            var battery = performance.installedBattery.GetComponent(typeof(EngineComponent)) as EngineComponent;
            if (battery == null) { return false; }
            return (battery.charge > 0f || c.engineOn) && battery.condition > 0f;
        }

        static void Blink()
        {
            // The hazard lights own the lamps while they blink; the indicator just ends.
            if (car.hazardLightsOn) { side = 0; return; }
            if (!Powered(car)) { Stop(); return; }
            bool on = (Time.time - started) % (2f * Half) < Half;
            if (on == lit) { return; }
            lit = on;
            SetSide(on, on);
        }

        // Back to what the headlight switch says (the hazard lights only re-enable the lights).
        static void Stop()
        {
            if (car != null && side != 0) { SetSide(car.headlightsOn, car.headlightsOn); }
            side = 0;
        }

        static void SetSide(bool glowing, bool lights)
        {
            bool left = side < 0;
            // The game's off materials: frontHeadlightMatOff2 on the right lamp, frontHeadlightMatOff on the left one.
            Material frontOff = left ? car.frontHeadlightMatOff : car.frontHeadlightMatOff2;
            SetLamp(left ? car.frontLHeadlight : car.frontRHeadlight, glowing ? car.frontHeadlightMatOn : frontOff);
            SetLamp(left ? car.rearLHeadlight : car.rearRHeadlight, glowing ? car.rearHeadlightMatOn : car.rearHeadlightMatOff);
            SetLight(left ? car.lightFrontLHeadlight : car.lightFrontRHeadlight, lights);
            // The rear light sources are crossed in the game: lightRearLHeadlight lights the right
            // side and lightRearRHeadlight the left one (user's test 2 of 2.1, 2026-11-29: left lamp
            // on, right light source on). The hazard lights switch both, so the game never shows it.
            SetLight(left ? car.lightRearRHeadlight : car.lightRearLHeadlight, lights);
        }

        static void SetLamp(GameObject lamp, Material material)
        {
            var renderer = lamp == null ? null : lamp.GetComponent(typeof(Renderer)) as Renderer;
            if (renderer != null && material != null) { renderer.material = material; }
        }

        static void SetLight(GameObject source, bool enabled)
        {
            var light = source == null ? null : source.GetComponent(typeof(Light)) as Light;
            if (light != null) { light.enabled = enabled; }
        }
    }
}
