namespace NorasJalopyMods
{
    // Repair kit is never used up: the used budget of the repair kit stays (hook RepairKitSites.Use).
    public static class CheatRepairKitUnlimited
    {
        internal static readonly ModSwitch kitUnlimited = new ModSwitch(ModKeys.RepairKitUnlimited);
    }
}
