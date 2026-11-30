using UnityEngine;

namespace NorasJalopyMods
{
    // Indicators of Extra key bindings: Jalopy has no turn signals.
    // The hazard lights blink all four lamps (CarLogic.HazardLights: lamps on 0.5 s, off 0.5 s); an
    // indicator blinks the lamps of one side only, front and rear, the same way, without the
    // hazard's click sound. Its key switches it on and off; the other side's key moves the blinking
    // over. The hazard lights take over: while they are on, the keys do nothing, and switching them
    // on stops the indicator. The hook is a prefix in HazardsLogic.Update (the dashboard's hazard
    // button exists once, in the player's car), so the blinking goes on when the player gets out,
    // like the hazard lights. Not saved: after loading a game the indicator is off.
    // Sides by CarLogic's fields: frontLHeadlight/rearLHeadlight (FL_HeadLight, L_RearLight) are on
    // the side of the driver's seat and the driver's door (L_Seat, L_Door), the left side.
    public static class HelperIndicators
    {
        const float Half = 0.5f;   // CarLogic.HazardLights, game 1.0

        static CarLogic car;
        static int side;           // -1 left, 1 right, 0 off
        static float started;
        static bool lit;
        // The car whose rear light sources were matched (see MatchRearLights).
        static CarLogic matched;

        public static void Tick(HazardsLogic hazards)
        {
            try
            {
                if (car == null) { side = 0; }   // a new scene (loaded game) destroys the car
                if (QolExtraButtons.Enabled) { MatchRearLights(hazards); }
                bool left = QolExtraButtons.Pressed("IndicatorLeft");
                bool right = !left && QolExtraButtons.Pressed("IndicatorRight");
                if ((left || right) && QolExtraButtons.OwnCar(hazards)) { Press(hazards, left ? -1 : 1); }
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
                Messages.Log("ExtraButtons.IndicatorOff", "Extra buttons: " + name + " indicator off");
                return;
            }
            if (!Powered(c)) { Messages.Show("ExtraButtons.IndicatorRefused", "Extra buttons: " + name + " indicator not switched, no battery power"); return; }
            if (side != 0) { Stop(); }
            car = c;
            side = pressed;

            started = Time.time;
            lit = false;
            Messages.Log("ExtraButtons.IndicatorOn", "Extra buttons: " + name + " indicator on");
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
            // side and lightRearRHeadlight the left one (left lamp
            // on, right light source on). The hazard lights switch both, so the game never shows it.
            GameObject rear = left ? car.lightRearRHeadlight : car.lightRearLHeadlight;
            SetLight(rear, lights);
        }

        // The two rear light sources differ in colour (game 1.0: LRLight RGBA 0.988/0.796/0.831/1,
        // RRLight 0.750/0.607/0.634/0, both pale pink); the hazard lights and the headlights switch
        // both, which hides it, but an indicator lights one side alone. Once per car the paler
        // source gets the colour of the redder one, its own alpha kept (the game sets RRLight's
        // alpha to 0 whenever the headlights come on), so both sides and all lights look the same.
        static void MatchRearLights(HazardsLogic hazards)
        {
            CarLogic c = hazards.carLogic == null ? null : hazards.carLogic.GetComponent(typeof(CarLogic)) as CarLogic;
            if (c == null || c == matched) { return; }
            matched = c;
            Light l = c.lightRearLHeadlight == null ? null : c.lightRearLHeadlight.GetComponent(typeof(Light)) as Light;
            Light r = c.lightRearRHeadlight == null ? null : c.lightRearRHeadlight.GetComponent(typeof(Light)) as Light;
            if (l == null || r == null) { return; }
            if (Messages.Enabled) { Settings.Log("indicators: rear light sources " + Describe("L", l, c) + "; " + Describe("R", r, c)); }
            Light red = Redness(l.color) >= Redness(r.color) ? l : r;
            Light pale = red == l ? r : l;
            pale.color = new Color(red.color.r, red.color.g, red.color.b, pale.color.a);
            if (Messages.Enabled) { Settings.Log("indicators: " + pale.name + " set to the colour of " + red.name); }
        }

        static float Redness(Color c) { return c.r - (c.g + c.b) / 2f; }

        static string Describe(string name, Light light, CarLogic c)
        {
            Vector3 local = c.transform.InverseTransformPoint(light.transform.position);
            return name + " " + light.name + " colour " + light.color + " at x " + local.x.ToString("0.00");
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
