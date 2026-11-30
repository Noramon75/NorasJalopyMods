using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolCloseMapAfterRoute: catalog entry (game side: Route/QolCloseMapAfterRoute.cs).
    internal static class QolCloseMapAfterRoutePatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.CloseMapAfterRoute, Name = "Close map after route selection", Tab = ModTab.QualityOfLife, Category = "Car",
            Description = "Closes the travel book a moment after you choose a route in it.",
        };
    }
}
