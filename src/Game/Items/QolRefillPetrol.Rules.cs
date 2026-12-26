namespace NorasJalopyMods
{
    // Amounts of Refill petrol, without engine calls (tested outside Unity).
    internal static class QolRefillPetrolRules
    {
        // The litres of one portion: one, or what is left or still fits.
        internal static float Portion(float left, float room)
        {
            float litres = left < room ? left : room;
            return litres >= 1f ? 1f : litres < 0.001f ? 0f : litres;
        }
    }
}
