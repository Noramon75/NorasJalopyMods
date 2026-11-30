using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of CheatShopsBuyEverything: catalog entry and patch sites (game side: Shops/CheatShopsBuyEverything.cs).
    internal static class CheatShopsBuyEverythingPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.ShopsBuyEverything, Name = "Shops buy every good", Tab = ModTab.Cheats, Category = "Money",
            Description = "Shops pay for goods they refuse, such as broken parts and empty bottles, at the game's lowest sell value.",
        };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["ShopsBuyEverything.Shop"] = 10,
            ["ShopsBuyEverything.Notepad"] = 5,
            ["ShopsBuyEverything.Director"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Every read of ObjectPickup.sellValue in Shop, in DragRigidbody (notepad), and in the
            // Director's sold-goods log goes through CheatShopsBuyEverything.SellValue(pickup): "ldfld sellValue" becomes
            // "call CheatShopsBuyEverything.SellValue", the stack (an ObjectPickup in, a float out) stays the same.
            var sell = refs.Get("CheatShopsBuyEverything", "SellValue");
            counts["ShopsBuyEverything.Shop"] = SwapFloatField(module, "Shop", "ObjectPickup", "sellValue", sell, null);
            counts["ShopsBuyEverything.Notepad"] = SwapFloatField(module, "DragRigidbody", "ObjectPickup", "sellValue", sell, null);
            counts["ShopsBuyEverything.Director"] = SwapFloatField(module, "Director", "ObjectPickup", "sellValue", sell, null);
        }
    }
}
