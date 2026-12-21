namespace NorasJalopyMods
{
    // Border boxes shown, a debug display of the debug console build (docs/game/border.md): the
    // switch for the see-through boxes of every border post. The drawing is in the console
    // (src/Console/DevBorderZone.cs), called from the BorderUpdate hook.
    public static class BigBorderBoxes
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.BorderBoxes);

        internal static bool On { get { return on.On; } }
    }
}
