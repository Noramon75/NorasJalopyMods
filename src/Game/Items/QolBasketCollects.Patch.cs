using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolBasketCollects: catalog entry and patch sites (game side: Items/QolBasketCollects.cs).
    internal static class QolBasketCollectsPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.BasketCollects, Name = "Basket collects", Tab = ModTab.QualityOfLife, Category = "Shops", Warning = true,
            WarningText = "Moves items between your hands in a new way; an item may end up in an unexpected hand.",
            Description = "Clicking an item while you carry a basket puts it straight into the basket; one hand must be free.",
            Help = "Works with the shop basket and other carried containers with their own storage, in any hand. One hand must be free: the item passes through it on its way into the basket.\n\nWith several baskets the item goes into the first one in hand order that has room, where the game puts it when you place it yourself. If it fits in none, you pick it up as usual. Items lying in a basket you carry are taken out as usual. The car key, passport, wallet, wheels, and the car jack never go into a basket.",
        };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["BasketCollects.PickUp"] = 1,
            ["BasketCollects.Tick"] = 1,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // Basket collects: prefix QolBasketCollects.BeforePickUp(this) in ObjectPickup.PickUp (the
            // coroutine method the click sends "PickUp" to; the prefix runs when it is called) and
            // QolBasketCollects.Tick(this) in DragRigidbody.Update, which places the item after the pick-up.
            counts["BasketCollects.PickUp"] = Prefix(module, "ObjectPickup", "PickUp", refs.Get("QolBasketCollects", "BeforePickUp"));
            counts["BasketCollects.Tick"] = Prefix(module, "DragRigidbody", "Update", refs.Get("QolBasketCollects", "Tick"));
        }
    }
}
