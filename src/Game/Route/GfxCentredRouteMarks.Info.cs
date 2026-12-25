namespace NorasJalopyMods
{
    // Catalog entry of GfxCentredRouteMarks, compiled into the app and the game (game side: Route/GfxCentredRouteMarks.cs).
    internal static class GfxCentredRouteMarksInfo
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.CentredRouteMarks, Name = "Route marks on the titles", Tab = ModTab.Graphics, Category = "Route",
            Description = "Repositions the route marks after selecting a route.",
            Warning = true, WarningText = "Might still look strange in some languages.",
        };
    }
}
