using System;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Hooks of the Laika catalogue (EngineComponentsCataloguePage) shared by
    // Laika shops stock all extras, Paints and decals: more per shop, Extras cannot be bought twice, and Hard+'s tool rack limit
    // (LaikaDealer/HelperLaikaCatalogue).
    public static class CataloguePage
    {
        // Whether the extras page is changed: the picks, and the slots of extras taken out.
        static bool Extras { get { return QolLaikaAllExtras.AllExtras || QolNoDoubleExtras.NoTwice || BigHardMode.IsHardPlus; } }

        // EngineComponentsCataloguePage.engNumHolder while the extras are on view.
        const int ExtrasView = 148;

        // End of SpawnGo (an order was paid and its goods lie on the pallet): the extras on view are
        // filled again without the ones just bought. The game keeps the order on the receipt, so a
        // second click on the buy button would deliver it again: one with an extra is cleared.
        public static void AfterSpawnGo(EngineComponentsCataloguePage page)
        {
            if (!QolNoDoubleExtras.NoTwice || page == null) { return; }
            try
            {
                if (QolNoDoubleExtras.HasExtra(page.shoppingList)) { page.ClearShoppingList(); }
                if (page.engNumHolder == ExtrasView) { page.ExtrasGo(); }
            }
            catch (Exception e) { Log(Level.Error, "Laika extras after an order: " + e.Message); }
        }

        // End of SelectExtras: remove extras the car already has (Extras cannot be bought twice), add
        // picks up to 7 (all extras) and apply the tool rack substitution to every entry.
        public static void AfterSelectExtras(EngineComponentsCataloguePage page)
        {
            bool all = QolLaikaAllExtras.AllExtras;
            bool once = QolNoDoubleExtras.NoTwice;
            bool rack = BigHardMode.IsHardPlus;
            if (!all && !once && !rack) { return; }
            try { HelperLaikaCatalogue.SelectExtras(page, all, once, rack); }
            catch (Exception e) { Log(Level.Error, "Laika extras: " + e.Message); }
        }

        // End of ExtrasGo: fills the slots 4..n the game hides.
        public static void AfterExtrasGo(EngineComponentsCataloguePage page)
        {
            if (!Extras) { return; }
            try
            {
                HelperLaikaCatalogue.GoExtras(page);
                if (QolNoDoubleExtras.NoTwice) { HelperLaikaCatalogue.TakeOutBought(page); }
            }
            catch (Exception e) { Log(Level.Error, "Laika extras page: " + e.Message); }
        }

        // Start of ComponentGo (every category of the catalogue, also the engine parts): shows the
        // first slots again that AfterExtrasGo hid on an extras page with fewer than three offers;
        // the extras page hides them again at its end. Every category has to show them again,
        // otherwise after an empty extras page the next other category would lack its first
        // three entries.
        public static void BeforeComponentGo(EngineComponentsCataloguePage page)
        {
            if (!Extras) { return; }
            try { HelperLaikaCatalogue.ShowHiddenSlots(page); }
            catch (Exception e) { Log(Level.Error, "Laika category: " + e.Message); }
        }

        // End of PaintDecalsGo: shows the first slots again that AfterExtrasGo hid, and fills the
        // slots 5..n the game hides.
        public static void AfterPaintDecalsGo(EngineComponentsCataloguePage page)
        {
            try
            {
                if (Extras) { HelperLaikaCatalogue.ShowHiddenSlots(page); }
                if (QolLaikaMorePaints.MorePaints) { QolLaikaMorePaints.GoPaints(page); }
            }
            catch (Exception e) { Log(Level.Error, "Laika paints page: " + e.Message); }
        }
    }
}
