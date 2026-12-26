using System;
using System.Collections.Generic;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // "Nora's Mods" in the title screen's options book (docs/game/menu.md#mod-menu-in-the-options-book):
    // an entry below "Mitwirkende" opens the same overview of areas and the same area pages as the
    // pause menu (AutoPauseModMenuRules), built from the book's own widgets inside the book's
    // panel. A click changes the mod through Settings.Apply; no game scene runs here, so every
    // change takes effect when a game is started or continued. Always there while the mod assembly
    // runs, with no switch of its own.
    //
    // No patch site: the component on the book (MainMenuBook) is attached from MenuStart and builds
    // the entry the first time the options' main page shows (after the book's Start and the
    // language choice set its texts and fonts). The entry is a child of the main page's object
    // (optionsMenuMain[0]), so the game shows and hides it with that page. The mod's page is a
    // sibling of the book's option pages and is shown the way the game shows them: the main page
    // is switched off, the mod's page on; leaving it calls the book's OpenOptions.
    public static class AutoTitleModMenu
    {
        // From MenuStart.Attach (prefix of MainMenuBook.Start, the title screen).
        public static void Attach(MainMenuBook book)
        {
            if (book == null || book.GetComponent(typeof(TitleModMenu)) != null) { return; }
            TitleModMenu menu = book.gameObject.AddComponent(typeof(TitleModMenu)) as TitleModMenu;
            if (menu != null) { menu.Book = book; }
        }
    }

    public class TitleModMenu : MonoBehaviour
    {
        const string EntryName = "NJM_ModsEntry";
        const string EntryText = "NORA'S MODS";
        const string MenuTitle = "NORA'S MODS";
        // Local positions in the book's options object ("UI Root/Options"), measured with game
        // 1.0's options book (UI root 1050 units high): the panel's paper spans x -626 to 620 and
        // y -470 to 448, the page titles sit at y 322, the credits text spans x -603 to 593, the
        // Back and Accept buttons sit at y -451 in the panel's lower strip (from -428 down).
        const float Left = -603f;
        const float Right = 593f;
        const float ColumnGap = 60f;
        const int Columns = 2;
        // Rows of an area page: 22 rows high per column from y 230 down to -358 (a header below
        // other rows takes half a row more, AutoPauseModMenuRules.HeaderGap), the status line at -400.
        const float TopRow = 230f;
        const float RowStep = 28f;
        const int Rows = 22;
        const int RowFont = 24;
        const float StatusY = -400f;
        const int TextFont = 22;
        // Overview: the areas like the main page's entries, the legend LegendGap below the last one.
        const float AreaTop = 237f;
        const float LegendGap = 71f;
        // An open drop-down stays between these heights, inside the paper above the button strip.
        const float ListTop = 440f;
        const float ListBottom = -425f;
        const int ListFont = 24;

        internal MainMenuBook Book;
        GameObject mainPage;
        MenuRow entry;
        AudioClip clickAudio;

        GameObject root;
        MenuRow title;
        MenuRow status;
        MenuRow back;
        MenuRow pageButton;
        readonly MenuPages pages = new MenuPages();
        ModView view;
        readonly List<List<int>> areaPages = new List<List<int>>();
        readonly List<MenuRow> areaRows = new List<MenuRow>();
        readonly List<Binding> bindings = new List<Binding>();
        int area = -1;
        int areaPage;
        bool open;
        bool backRequested;
        bool listWasOpen;
        string message = "";
        // The key of the mod whose switch-on question the status line shows (Clicked), or null.
        string confirming;

        sealed class Binding
        {
            public int Page;
            public ModInfo Mod;
            // The fixes' one switch ("S.C.R.E.W. Bugs") of this area (Mod null).
            public ModViewTab All;
            public MenuRow Row;
            public MenuPopup List;
        }

        void Update()
        {
            try
            {
                if (entry != null || Book == null) { return; }
                if (Book.optionsMenuMain == null || Book.optionsMenuMain.Length == 0 || Book.optionsMenuMain[0] == null) { enabled = false; return; }
                if (Book.optionsMenuMain[0].activeInHierarchy) { AddEntry(); }
            }
            catch (Exception e)
            {
                Log(Level.Error, "title mod menu: entry failed: " + e);
                enabled = false;
            }
        }

        void AddEntry()
        {
            mainPage = Book.optionsMenuMain[0];
            Transform credits = MenuKit.Child(mainPage.transform, "Credits");
            if (credits == null) { Log(Level.Warn, "title mod menu: no Credits entry on the options page; no mod menu"); enabled = false; return; }
            Transform audio = MenuKit.Child(mainPage.transform, "Audio");
            // The main page's step between entries (Ton to Mitwirkende: 42 units).
            float step = audio != null ? audio.localPosition.y - credits.localPosition.y : 42f;
            MainMenuClickers clickers = credits.GetComponent(typeof(MainMenuClickers)) as MainMenuClickers;
            if (clickers != null) { clickAudio = clickers.audioClip; }
            entry = MenuRow.Button(credits, mainPage.transform, EntryName);
            entry.SetText(EntryText);
            entry.Place(credits.localPosition.x, credits.localPosition.y - step);
            entry.Click.Clicked = Open;
            Log(Level.Debug, "title mod menu: entry added below the credits entry");
        }

        void LateUpdate()
        {
            try
            {
                if (!open) { return; }
                // Escape (the EscChecker's keys) is handled here, after every Update of this frame:
                // the main page's EscChecker is off while this page shows and comes back only with
                // Back, so the same press cannot also close the options. A press that closes an open
                // drop-down does only that.
                bool listOpen = false;
                foreach (Binding b in bindings) { if (b.List != null && b.List.IsOpen) { listOpen = true; } }
                if (Input.GetButtonDown("Cancel") || Input.GetKeyDown("escape"))
                {
                    if (listOpen) { CloseLists(); listOpen = false; }
                    else if (!listWasOpen) { backRequested = true; }
                }
                listWasOpen = listOpen;
                if (!backRequested) { return; }
                backRequested = false;
                Back();
            }
            catch (Exception e) { Log(Level.Error, "title mod menu failed: " + e); }
        }

        void Open()
        {
            if (open || mainPage == null || !mainPage.activeInHierarchy) { return; }
            try
            {
                if (root == null) { Build(); }
                if (root == null) { return; }
            }
            catch (Exception e)
            {
                Log(Level.Error, "title mod menu: build failed: " + e);
                Discard();
                return;
            }
            // As the book's OpenOptionsCredits: the main page off, the sub page on.
            foreach (GameObject go in Book.optionsMenuMain) { if (go != null) { go.SetActive(false); } }
            root.SetActive(true);
            open = true;
            listWasOpen = false;
            Click();
            ShowOverview();
            Log(Level.Debug, "title mod menu opened");
        }

        // Back: from an area to the overview, from the overview to the options' main page.
        void Back()
        {
            Click();
            if (area >= 0) { ShowOverview(); return; }
            CloseLists();
            root.SetActive(false);
            pages.Show(-1);
            open = false;
            Book.OpenOptions();
            Log(Level.Debug, "title mod menu closed");
        }

        // The book's click sound, as its own entries and Back buttons play it.
        void Click()
        {
            if (clickAudio != null && Book.audio != null) { Book.audio.PlayOneShot(clickAudio, 1f); }
        }

        void CloseLists()
        {
            foreach (Binding b in bindings) { if (b.List != null) { b.List.Close(); } }
        }

        void ShowOverview()
        {
            CloseLists();
            confirming = null;
            area = -1;
            pages.Show(0);
            title.SetText(MenuTitle);
            pageButton.Show(false);
            SetStatus(message = "");
            Refresh();
        }

        void ShowArea(int a, int page)
        {
            CloseLists();
            confirming = null;
            area = a;
            areaPage = page;
            List<int> list = areaPages[a];
            pages.Show(list[page]);
            title.SetText(MenuTitle + ": " + view.Tabs[a].Title.ToUpperInvariant());
            pageButton.Show(list.Count > 1);
            pageButton.SetText("PAGE " + (page + 1) + "/" + list.Count);
            SetStatus(message = "");
            Refresh();
        }

        // After a failed Build: the half-built pages and their lists go, so the next click builds
        // them from scratch instead of adding to stale indexes.
        void Discard()
        {
            if (root != null) { Destroy(root); root = null; }
            pages.Clear();
            areaPages.Clear();
            areaRows.Clear();
            bindings.Clear();
        }

        void Build()
        {
            GameObject[] credits = Book.optionsMenuCredits;
            GameObject[] gameplay = Book.optionsMenuGameplay;
            Transform invert = Book.lookInvertObj != null ? Book.lookInvertObj.transform : null;
            Transform gameplayPage = gameplay != null && gameplay.Length > 0 && gameplay[0] != null ? gameplay[0].transform : null;
            Transform creditsPage = credits != null && credits.Length > 0 && credits[0] != null ? credits[0].transform : null;
            Transform text = gameplayPage != null ? MenuKit.Child(gameplayPage, "LookSensitivity") : null;
            Transform accept = gameplayPage != null ? MenuKit.Child(gameplayPage, "Accept") : null;
            Transform backTemplate = creditsPage != null ? MenuKit.Child(creditsPage, "Back") : null;
            Transform entryTemplate = MenuKit.Child(mainPage.transform, "Credits");
            if (invert == null || text == null || accept == null || backTemplate == null || entryTemplate == null)
            {
                Log(Level.Warn, "title mod menu: a widget of the options book is missing; no mod menu");
                return;
            }
            // The current language's traffic density drop-down (the book picks it in Start).
            Transform listTemplate = Book.aiTrafficDensityTextObj != null ? Book.aiTrafficDensityTextObj.transform : null;

            // A sibling of the book's option pages, so the clones share their panel.
            root = MenuKit.Group("NJM_ModBook", mainPage.transform.parent);
            Transform r = root.transform;
            view = new ModView(ModCatalog.Current, true, Settings.DevBuild);

            // The page title: the main page's title label ("HAUPT") without its entries.
            title = MenuRow.Text(mainPage.transform, r, "NJM_ModBookTitle");
            for (int i = title.Go.transform.childCount - 1; i >= 0; i--) { DestroyImmediate(title.Go.transform.GetChild(i).gameObject); }
            Component esc = title.Go.GetComponent(typeof(EscChecker));
            if (esc != null) { DestroyImmediate(esc); }
            title.Place(mainPage.transform.localPosition.x, mainPage.transform.localPosition.y);

            status = MenuRow.Text(text, r, "NJM_ModBookStatus");
            status.Label.fontSize = TextFont;
            status.Centred(StatusY, Mathf.RoundToInt(Right - Left));
            status.Place((Left + Right) / 2f, StatusY);
            back = MenuRow.Button(backTemplate, r, "NJM_ModBookBack");
            back.Go.transform.position = backTemplate.position;
            back.Click.Clicked = () => backRequested = true;
            pageButton = MenuRow.Button(accept, r, "NJM_ModBookPage");
            pageButton.Go.transform.position = accept.position;
            pageButton.Click.Clicked = () => { if (area >= 0) { Click(); ShowArea(area, (areaPage + 1) % areaPages[area].Count); } };

            // The overview: the areas like the main page's entries, then a short legend.
            GameObject overview = MenuKit.Group("NJM_ModBookOverview", r);
            pages.Add(overview);
            float entryX = mainPage.transform.localPosition.x + entryTemplate.localPosition.x;
            float entryLeft = entryX - (entryTemplate.GetComponent(typeof(UIWidget)) is UIWidget w ? w.width / 2f : 189f);
            float entryStep = entry.Go.transform.localPosition.y < entryTemplate.localPosition.y ? entryTemplate.localPosition.y - entry.Go.transform.localPosition.y : 42f;
            for (int a = 0; a < view.Tabs.Count; a++)
            {
                int index = a;
                MenuRow row = MenuRow.Button(entryTemplate, overview.transform, "NJM_Area" + a);
                LeftColumn(row, entryLeft, AreaTop - a * entryStep, Mathf.RoundToInt(Right - entryLeft));
                row.Click.Clicked = () => { Click(); ShowArea(index, 0); };
                areaRows.Add(row);
            }
            string[] legend =
            {
                "Click a mod to switch it. Changes are saved at once, as the app saves them, and take effect when a game is started or continued.",
                "[ffb000](!)[-] the app warns     [ff7070](achievement)[-] may cost a Steam achievement     [70d070](achievement)[-] helps to get one",
                "[a0a0a0](new places)[-] for what the game generates from then on: routes, shops, wrecks, the scrapyard, the motel, the catalogue",
            };
            float legendTop = AreaTop - view.Tabs.Count * entryStep - LegendGap;
            for (int i = 0; i < legend.Length; i++)
            {
                MenuRow line = MenuRow.Text(text, overview.transform, "NJM_Legend" + i);
                line.Label.fontSize = TextFont;
                LeftColumn(line, entryLeft, legendTop - i * RowStep, Mathf.RoundToInt(Right - entryLeft));
                line.SetText(legend[i]);
            }

            // The areas, in two columns between Left and Right.
            int columnWidth = Mathf.RoundToInt((Right - Left - ColumnGap) / Columns);
            float[] xs = { Left, Left + columnWidth + ColumnGap };
            for (int a = 0; a < view.Tabs.Count; a++)
            {
                var list = new List<int>();
                areaPages.Add(list);
                List<List<List<ModMenuItem>>> layout = AutoPauseModMenuRules.Pages(view.Tabs[a], Rows, Columns, false);
                for (int p = 0; p < layout.Count; p++)
                {
                    GameObject pageGo = MenuKit.Group("NJM_ModBookArea" + a + "_" + (p + 1), r);
                    int pageIndex = pages.Add(pageGo);
                    list.Add(pageIndex);
                    for (int c = 0; c < layout[p].Count; c++)
                    {
                        for (int k = 0; k < layout[p][c].Count; k++)
                        {
                            AddItem(layout[p][c][k], view.Tabs[a], pageGo.transform, pageIndex, invert, text, listTemplate, xs[c], TopRow - layout[p][c][k].Row * RowStep, columnWidth);
                        }
                    }
                }
            }
            root.SetActive(false);
            Log(Level.Info, "title mod menu built: " + view.Tabs.Count + " areas, " + (pages.Count - 1) + " area pages, " + bindings.Count + " rows");
        }

        void AddItem(ModMenuItem item, ModViewTab tab, Transform parent, int page, Transform invert, Transform text, Transform listTemplate, float x, float y, int width)
        {
            if (item.Kind == ModMenuItemKind.SelectAll)
            {
                var all = new Binding { Page = page, All = tab };
                all.Row = MenuRow.Button(invert, parent, "NJM_SelectAll");
                all.Row.Label.fontSize = RowFont;
                LeftColumn(all.Row, x, y, width);
                all.Row.Click.Clicked = () => SelectAllClicked(tab);
                all.Row.Click.Hovered = over => SetStatus(over ? AutoPauseModMenuRules.SelectAllDescription : message);
                bindings.Add(all);
                return;
            }
            if (item.Kind == ModMenuItemKind.Header)
            {
                MenuRow header = MenuRow.Text(text, parent, "NJM_Header");
                header.Label.fontSize = RowFont;
                LeftColumn(header, x, y, width);
                header.SetText(item.Header);
                return;
            }
            ModInfo mod = item.Mod;
            var b = new Binding { Page = page, Mod = mod };
            // A list (Time of day fixed) as the book's drop-down; a game without the template
            // gets the click-cycling row.
            if (mod.HasOptions && !mod.ThreeWay && listTemplate != null)
            {
                var list = new MenuPopup(listTemplate, parent, "NJM_Mod_" + mod.Key, AutoPauseModMenuRules.ListItems(mod), ListFont, ListTop, ListBottom);
                if (list.Valid)
                {
                    b.List = list;
                    b.Row = list.Row;
                    list.Changed = index => ListChosen(mod, index);
                }
                else { Destroy(list.Row.Go); }
            }
            if (b.Row == null)
            {
                b.Row = MenuRow.Button(invert, parent, "NJM_Mod_" + mod.Key);
                b.Row.Click.Clicked = () => Clicked(mod);
            }
            else { b.Row.Click.Clicked = () => ListClicked(mod); }
            b.Row.Label.fontSize = RowFont;
            LeftColumn(b.Row, x, y, width);
            b.Row.Click.Hovered = over => Hovered(mod, over);
            bindings.Add(b);
        }

        // The book centres the lines of its pages; in two columns of mods the names and values
        // read better from a common left edge.
        static void LeftColumn(MenuRow row, float x, float y, int width)
        {
            row.Column(x, y, width);
            if (row.Label != null) { row.Label.alignment = NGUIText.Alignment.Left; }
        }

        void Clicked(ModInfo mod)
        {
            ModSettings settings = Settings.Current();
            string asked = confirming;
            confirming = null;
            string blocked = AutoPauseModMenuRules.Blocked(ModCatalog.Current, mod, settings);
            if (blocked != null) { SetStatus(message = blocked); return; }
            // A switch with a list without its drop-down switches on at the mod's default option.
            string value = AutoPauseModMenuRules.NextValue(mod, settings, mod.DefaultIndex);
            // A mod with a lock rule (ModInfo.Rule) asks first when it is switched on (ModCatalog.AsksOnSwitchOn); a
            // second click on it is the yes, anything else leaves it off.
            if (AutoPauseModMenuRules.Asks(ModCatalog.Current, mod, settings, value) && asked != mod.Key)
            {
                confirming = mod.Key;
                SetStatus(message = AutoPauseModMenuRules.LockQuestion(mod));
                return;
            }
            Change(mod, value, AutoPauseModMenuRules.TurnedOff(ModCatalog.Current, mod, settings, value).Count > 0);
        }

        // "S.C.R.E.W. Bugs": every fix on or off (ModSettings.With switches them all through one key).
        void SelectAllClicked(ModViewTab tab)
        {
            confirming = null;
            string value = AutoPauseModMenuRules.SelectAllNext(tab, Settings.Current());
            string refused = Settings.Apply(tab.SelectAllKeys[0], value);
            message = refused != null ? "Not changed: " + refused : AutoPauseModMenuRules.SelectAllText(tab, Settings.Current()) + ". " + AutoPauseModMenuRules.TitleAppliesText(ModApplies.Now);
            Log(Level.Info, "title mod menu: fixes=" + value + (refused != null ? " refused: " + refused : ""));
            SetStatus(message);
            Refresh();
        }

        // A click on a drop-down's row opens the list (UIPopupList); a blocked one stays closed
        // and says why.
        void ListClicked(ModInfo mod)
        {
            string blocked = AutoPauseModMenuRules.Blocked(ModCatalog.Current, mod, Settings.Current());
            if (blocked != null) { SetStatus(message = blocked); }
        }

        void ListChosen(ModInfo mod, int index)
        {
            if (index == AutoPauseModMenuRules.ListIndex(mod, Settings.Current())) { return; }
            Change(mod, mod.Options[index].Value);
        }

        void Change(ModInfo mod, string value, bool lockedOff = false)
        {
            string refused = lockedOff ? Settings.ApplyWithLockedOff(mod.Key, value) : Settings.Apply(mod.Key, value);
            if (refused != null)
            {
                message = "Not changed: " + refused;
                Log(Level.Info, "title mod menu: " + mod.Key + "=" + value + " refused: " + refused);
            }
            else
            {
                message = mod.Name + ": " + AutoPauseModMenuRules.Value(mod, Settings.Current()) + ". " + AutoPauseModMenuRules.TitleAppliesText(mod.Applies);
                Log(Level.Info, "title mod menu: " + mod.Key + "=" + value);
            }
            SetStatus(message);
            Refresh();
        }

        void Hovered(ModInfo mod, bool over)
        {
            if (!over) { SetStatus(message); return; }
            string blocked = AutoPauseModMenuRules.Blocked(ModCatalog.Current, mod, Settings.Current());
            string description = string.IsNullOrEmpty(mod.Description) ? mod.Name : mod.Description;
            SetStatus(blocked ?? description);
        }

        void SetStatus(string text)
        {
            if (status != null) { status.SetText(text ?? ""); }
        }

        // The texts of the shown page from the current settings.
        void Refresh()
        {
            ModSettings settings = Settings.Current();
            ModCatalog catalog = ModCatalog.Current;
            if (area < 0)
            {
                for (int a = 0; a < areaRows.Count; a++) { areaRows[a].SetText(AutoPauseModMenuRules.AreaText(view.Tabs[a], settings)); }
                return;
            }
            int page = areaPages[area][areaPage];
            foreach (Binding b in bindings)
            {
                if (b.Page != page) { continue; }
                if (b.All != null) { b.Row.SetText(AutoPauseModMenuRules.SelectAllText(b.All, settings)); continue; }
                bool blocked = AutoPauseModMenuRules.Blocked(catalog, b.Mod, settings) != null;
                b.Row.SetText(AutoPauseModMenuRules.RowText(b.Mod, settings, true));
                b.Row.Blocked(blocked);
                if (b.List != null)
                {
                    b.List.Selected = AutoPauseModMenuRules.ListIndex(b.Mod, settings);
                    b.List.Enabled = !blocked;
                }
            }
        }
    }
}
