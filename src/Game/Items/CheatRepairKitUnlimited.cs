namespace NorasJalopyMods
{
    // Unlimited repair kit: the used budget of the repair kit stays (hook RepairKitSites.Use).
    public static class CheatRepairKitUnlimited
    {
        internal static readonly ModSwitch kitUnlimited = new ModSwitch(ModKeys.RepairKitUnlimited);
    }
}
