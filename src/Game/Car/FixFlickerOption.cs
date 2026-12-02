namespace NorasJalopyMods
{
    // Fix: Flickering lights option for the headlight (key FlickerOptionFix). The game's option to
    // prevent flickering lights is saved as preventFlickeringLights (MainMenuBook) and the street
    // lights read that key; CarLogic.FlickerLight, the flicker of the right front headlight for up to
    // 4 s each time the headlights are switched on, reads preventFlickerLight, which is never saved,
    // so the headlight flickered with the option on (docs/game/car.md). With the fix it reads the
    // option's key.
    public static class FixFlickerOption
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.FlickerOptionFix);

        // After each "ldstr preventFlickerLight" in CarLogic.FlickerLight.
        public static string Key(string key)
        {
            return on.On ? "preventFlickeringLights" : key;
        }
    }
}
