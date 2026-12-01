namespace NorasJalopyMods
{
    // Fix: Oil mix when skipping the tutorial (key TutorialOilFix): MainMenuClickers.
    // StartNewGameSkipTutorial saves the start parts for a new game and puts 10 litres with oil mix 3
    // (rich) into the tank, one step more oil than the optimal mix 2 (docs/game/menu.md). With the
    // fix the tank gets the optimal mix.
    public static class FixTutorialOil
    {
        public const int Optimal = 2;

        static readonly ModSwitch on = new ModSwitch(ModKeys.TutorialOilFix);

        // The 3 of ES2.Save(3, "fuelTankFuelMix") in StartNewGameSkipTutorial.
        public static int OilMix(int mix)
        {
            return on.On ? Optimal : mix;
        }
    }
}
