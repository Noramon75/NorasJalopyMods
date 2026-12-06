namespace NorasJalopyMods
{
    // Horn never breaks: CarHorn.Update counts the seconds the horn sounds (timeOn) and calls
    // BreakHorn at 15, which sets isDead (from then on the horn plays only its dead sound) and
    // unlocks the achievement "Hear me Roar". With the mod the limit is never reached.
    public static class QolHornNeverBreaks
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.HornNeverBreaks);

        // The constant 15 of "timeOn < 15" in CarHorn.Update, read every frame while the horn sounds.
        public static float BreakSeconds(float seconds)
        {
            return on.On ? float.PositiveInfinity : seconds;
        }
    }
}
