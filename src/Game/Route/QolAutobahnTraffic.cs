namespace NorasJalopyMods
{
    // More traffic on the German Autobahn (key AutobahnTraffic): on the road pieces of the legs
    // through Germany the AI traffic density d of the title menu gives d to 3 * d cars per piece
    // instead of the game's 0-2 (medium) or 4 (max). The count and the placing are in AICarSpawn.
    public static class QolAutobahnTraffic
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.AutobahnTraffic);

        internal static bool On { get { return on.On; } }
    }
}
