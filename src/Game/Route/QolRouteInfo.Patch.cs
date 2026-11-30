using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolRouteInfo: catalog entry (game side: Route/QolRouteInfo.cs).
    internal static class QolRouteInfoPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.RouteInfo, Name = "Route info", Tab = ModTab.QualityOfLife, Category = "Border & routes",
            Description = "Shows length, stop, weather, and road of the route that Automatic route selection chose.",
        };
    }
}
