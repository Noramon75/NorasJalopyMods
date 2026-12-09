namespace NorasJalopyMods
{
    // Route marks on the titles (docs/game/route.md#route-marks-on-the-titles): the travel book's red
    // circle and red crosses stand on the route titles (HelperRouteMarks) whether or not Time trial
    // shows its record lines. The time trial's travel book component, which every game scene has,
    // reads the switch and places the markers every frame, so the switch acts at once.
    public static class GfxCentredRouteMarks
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.CentredRouteMarks);

        internal static bool On { get { return on.On; } }
    }
}
