using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolBasketCollects: patch sites (game side: Items/QolBasketCollects.cs).
    internal static class QolBasketCollectsPatch
    {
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
