namespace NorasJalopyMods
{
    // Durability with decimals (QoL > Items), docs/game/items.md. The notepad line of a car part or
    // tyre ("Condition : x/y", DragRigidbody.SetEngineCompUI1) rounds the condition to a whole
    // number (Mathf.Round) before printing it; with the mod it shows one decimal. The durability
    // after the slash stays as the game prints it.
    public static class QolDurabilityDecimals
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.DurabilityDecimals);

        // Replaces Mathf.Round of the condition: unrounded while the mod is on.
        public static float Round(float condition)
        {
            return on.On ? condition : UnityEngine.Mathf.Round(condition);
        }

        // Replaces Single.ToString() of the rounded condition (the float's address on the stack).
        public static string Text(ref float condition)
        {
            return QolDurabilityDecimalsRules.Condition(condition, on.On);
        }
    }
}
