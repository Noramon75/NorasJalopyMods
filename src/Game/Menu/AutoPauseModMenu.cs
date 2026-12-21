using System;
using System.Collections.Generic;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // "Nora's Mods" in the pause menu (docs/game/menu.md#mod-menu-in-the-pause-menu): an entry below
    // "Optionen" opens an overview of the areas of the shared view (the app's tabs); each area opens
    // its mods, grouped by category, in two columns and as many pages as needed. A click on a row
    // changes the mod through Settings.Apply at once (the app's rules; mods.ini is written as the
    // app writes it). Always there while the mod assembly runs, with no switch of its own.
    //
    // No patch site: the component on the pause menu's object (mainMenu, the main camera) builds the
    // entry at the scene start and mirrors the "Optionen" entry's visibility, fade, and collider
    // every frame, so the entry follows every page change the game makes. The pages are clones of
    // the game's own option widgets (MenuKit), shown like the game's confirmation pages: the main
    // list is hidden, mainMenu.isPaused is set to a value of its own (the game compares it with
    // == only and does nothing at that value), and Back or Escape restore the list.
    public static class AutoPauseModMenu
    {
        // From SceneStart.Attach (start of RouteGenerator.Start, the game scene).
        public static void Attach()
        {
            mainMenu menu = UnityEngine.Object.FindObjectOfType(typeof(mainMenu)) as mainMenu;
            if (menu == null || menu.pauseUI == null || menu.pauseUI.Length < 15) { return; }
            if (menu.GetComponent(typeof(PauseModMenu)) != null) { return; }
            PauseModMenu page = menu.gameObject.AddComponent(typeof(PauseModMenu)) as PauseModMenu;
            if (page != null) { page.Init(menu); }
        }
    }

    public class PauseModMenu : MonoBehaviour
    {
        // mainMenu.isPaused while the mod's pages show (the game uses 0 to 7, and 40 for the key
        // page's capture).
        const int PausedHere = 8;
        const string EntryName = "NJM_ModsEntry";
        const string EntryText = "Nora's Mods";
        const string MenuTitle = "Nora's Mods";
        // The game's step between pause menu rows.
        const float RowStep = 25f;
        // Rows of an area page: 19 rows high per column from y 235 down to -215 (a header below
        // other rows takes half a row more, AutoPauseModMenuRules.HeaderGap), the status line at -245,
        // the buttons at AutoPauseLayout.ButtonsY: all inside the black bars (+-289).
        const float TopRow = 235f;
        // The overview's first area row: the rows go down 1.5 rows each and end above the legend at
        // y -120 also with seven areas.
        const float OverviewTop = 160f;
        const int Rows = 19;
        const float StatusY = -245f;
        const int Columns = 2;
        const float ColumnGap = 80f;
        const float Margin = 60f;
        const int MaxColumnWidth = 620;

        mainMenu menu;
        MenuRow entry;
        UIWidget template;
        Collider templateCollider;

        GameObject root;
        MenuRow title;
        MenuRow status;
        MenuRow back;
        MenuRow pageButton;
        readonly MenuPages pages = new MenuPages();
        readonly HiddenObjects hidden = new HiddenObjects();
        ModView view;
        // Per area (tab): the indexes of its pages in pages.
        readonly List<List<int>> areaPages = new List<List<int>>();
        readonly List<MenuRow> areaRows = new List<MenuRow>();
        readonly List<Binding> bindings = new List<Binding>();
        int area = -1;
        int areaPage;
        bool open;
        bool backRequested;
        string message = "";
        // The key of the mod whose switch-on question the status line shows (Clicked), or null.
        string confirming;
        // Per switch with a list: the option its slider stands at, applied at the next switch-on
        // (the mod's DefaultIndex until the player picks one).
        readonly Dictionary<string, int> listIndexes = new Dictionary<string, int>();

        sealed class Binding
        {
            public int Page;
            public ModInfo Mod;
            // The fixes' one switch ("S.C.R.E.W. Bugs") of this area (Mod null).
            public ModViewTab All;
            public MenuRow Row;
            public MenuSlider Slider;
        }

        internal void Init(mainMenu owner)
        {
            menu = owner;
            GameObject options = menu.pauseUI[1];
            if (options == null) { return; }
            template = options.GetComponent(typeof(UIWidget)) as UIWidget;
            templateCollider = options.GetComponent(typeof(Collider)) as Collider;
            Transform parent = options.transform.parent;
            if (MenuKit.Child(parent, EntryName) != null) { return; }
            float y = options.transform.localPosition.y;
            // The entries below Optionen (Neustart, Nach Hause zurückkehren, Speichern & Beenden,
            // Fortsetzen) move down one row.
            foreach (int i in new[] { 2, 3, 8, 10 })
            {
                GameObject go = menu.pauseUI[i];
                if (go == null || go.transform.localPosition.y >= y) { continue; }
                Vector3 p = go.transform.localPosition;
                go.transform.localPosition = new Vector3(p.x, p.y - RowStep, p.z);
            }
            FadeReturnHome();
            entry = MenuRow.Button(options.transform, parent, EntryName);
            entry.SetText(EntryText);
            entry.Place(options.transform.localPosition.x, y - RowStep);
            entry.Click.Clicked = Open;
            Mirror();
            Log(Level.Debug, "mod menu: entry added below the options entry");
        }

        // Hard+ forbids returning home (BigHardMode.ReturnHome refuses the click): the entry
        // "Nach Hause zurückkehren" (pauseUI[10], label opt_pause_04; pauseUI[3] is "Speichern &
        // Beenden", which stays) is faded like a blocked row of the mod menu, which keeps its hover so
        // the click can still say why. The game fades the list in and out by the label's alpha
        // (TweenAlpha up to 1), so Mirror keeps the label at its share of the options entry's alpha.
        const int ReturnHomeRow = 10;
        UILabel fadedReturnHome;

        void FadeReturnHome()
        {
            if (BigHardModeRules.ReturnHomeAllowed(BigHardMode.HardLevel) || menu.pauseUI[ReturnHomeRow] == null) { return; }
            UIButton button = menu.pauseUI[ReturnHomeRow].GetComponent(typeof(UIButton)) as UIButton;
            if (button == null) { return; }
            Color c = button.defaultColor;
            c.a *= MenuRow.Faded;
            button.defaultColor = c;
            button.hover = c;
            fadedReturnHome = menu.pauseUI[ReturnHomeRow].GetComponent(typeof(UILabel)) as UILabel;
        }

        // The entry follows the Optionen entry: shown, faded, and clickable with it.
        void Mirror()
        {
            if (entry == null || template == null) { return; }
            if (fadedReturnHome != null) { fadedReturnHome.alpha = template.alpha * MenuRow.Faded; }
            entry.Show(template.gameObject.activeSelf);
            if (entry.Label != null) { entry.Label.alpha = template.alpha; }
            entry.Clickable(templateCollider != null && templateCollider.enabled);
        }

        void LateUpdate()
        {
            try
            {
                if (!open) { Mirror(); return; }
                // Escape is handled here, after mainMenu.Update read it (it ignores this isPaused
                // value), so the same press cannot also close the pause menu.
                if (Input.GetButtonDown("Pause")) { backRequested = true; }
                if (!backRequested) { return; }
                backRequested = false;
                Back();
            }
            catch (Exception e) { Log(Level.Error, "mod menu failed: " + e); }
        }

        void Open()
        {
            if (open || menu.isPaused != 1 || template == null || template.alpha < 0.95f) { return; }
            try
            {
                if (root == null) { Build(); }
                if (root == null) { return; }
            }
            catch (Exception e)
            {
                Log(Level.Error, "mod menu: build failed: " + e);
                Discard();
                return;
            }
            menu.isPaused = PausedHere;
            foreach (int i in new[] { 0, 1, 2, 3, 8, 10 }) { hidden.Hide(menu.pauseUI[i]); }
            hidden.Hide(entry.Go);
            root.SetActive(true);
            open = true;
            message = "";
            ShowOverview();
            Log(Level.Debug, "mod menu opened");
        }

        // Back: from an area to the overview, from the overview to the pause menu's list.
        void Back()
        {
            if (area >= 0) { ShowOverview(); return; }
            root.SetActive(false);
            pages.Show(-1);
            hidden.Restore();
            open = false;
            if (menu.isPaused == PausedHere) { menu.isPaused = 1; }
            Mirror();
            Log(Level.Debug, "mod menu closed");
        }

        void ShowOverview()
        {
            area = -1;
            confirming = null;
            pages.Show(0);
            title.SetText(MenuTitle);
            pageButton.Show(false);
            SetStatus(message = "");
            Refresh();
        }

        void ShowArea(int a, int page)
        {
            area = a;
            areaPage = page;
            confirming = null;
            List<int> list = areaPages[a];
            pages.Show(list[page]);
            title.SetText(MenuTitle + ": " + view.Tabs[a].Title);
            pageButton.Show(list.Count > 1);
            pageButton.SetText("Page " + (page + 1) + "/" + list.Count);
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
            GameObject[] ui = menu.pauseUI;
            foreach (int i in new[] { 0, 4, 5, 6, 7, 9 })
            {
                if (ui[i] == null) { Log(Level.Warn, "mod menu: a widget of the pause menu is missing; no mod menu"); return; }
            }
            Transform invert = ui[4].transform, text = ui[5].transform, slider = ui[6].transform;
            // The option page's container (the parent of its rows), so the clones share their panel.
            root = MenuKit.Group("NJM_ModMenu", invert.parent);
            Transform r = root.transform;
            view = new ModView(ModCatalog.Current, true, Settings.DevBuild);
            float width = MenuKit.ScreenWidth(root);

            title = MenuRow.Text(ui[0].transform, r, "NJM_ModMenuTitle");
            title.Place(0f, ui[0].transform.localPosition.y);
            status = MenuRow.Text(text, r, "NJM_ModMenuStatus");
            status.Centred(StatusY, Mathf.RoundToInt(width - 2 * Margin));
            // Back and Page stay at the places of the option page's Zurück and Akzeptieren on every
            // page, so a second click on Back at the same spot leads back another level.
            back = MenuRow.Button(ui[9].transform, r, "NJM_ModMenuBack");
            back.Place(ui[9].transform.localPosition.x, AutoPauseLayout.ButtonsY);
            back.Click.Clicked = () => backRequested = true;
            pageButton = MenuRow.Button(ui[7].transform, r, "NJM_ModMenuPage");
            pageButton.Place(ui[7].transform.localPosition.x, AutoPauseLayout.ButtonsY);
            pageButton.Click.Clicked = () => { if (area >= 0) { ShowArea(area, (areaPage + 1) % areaPages[area].Count); } };

            // The overview: one row per area, then a short legend of the row markers.
            GameObject overview = MenuKit.Group("NJM_ModMenuOverview", r);
            pages.Add(overview);
            for (int a = 0; a < view.Tabs.Count; a++)
            {
                int index = a;
                MenuRow row = MenuRow.Button(invert, overview.transform, "NJM_Area" + a);
                row.Centred(OverviewTop - a * RowStep * 1.5f, 600);
                row.Click.Clicked = () => ShowArea(index, 0);
                areaRows.Add(row);
            }
            string[] legend =
            {
                "Click a mod to switch it. Changes are saved at once, as the app saves them.",
                "[ffb000](!)[-] the app warns     [ff7070](achievement)[-] may cost a Steam achievement     [70d070](achievement)[-] helps to get one",
                "[a0a0a0](next load)[-] takes effect at the next load     [a0a0a0](new places)[-] for what the game generates from now on",
            };
            for (int i = 0; i < legend.Length; i++)
            {
                MenuRow line = MenuRow.Text(text, overview.transform, "NJM_Legend" + i);
                line.Centred(-120f - i * RowStep, Mathf.RoundToInt(width - 2 * Margin));
                line.SetText(legend[i]);
            }

            // The areas, in columns of the given width.
            int columnWidth = Math.Min(MaxColumnWidth, Mathf.RoundToInt((width - 2 * Margin - ColumnGap) / Columns));
            float[] xs = { -ColumnGap / 2f - columnWidth, ColumnGap / 2f };
            for (int a = 0; a < view.Tabs.Count; a++)
            {
                var list = new List<int>();
                areaPages.Add(list);
                List<List<List<ModMenuItem>>> layout = AutoPauseModMenuRules.Pages(view.Tabs[a], Rows, Columns);
                for (int p = 0; p < layout.Count; p++)
                {
                    GameObject pageGo = MenuKit.Group("NJM_ModMenuArea" + a + "_" + (p + 1), r);
                    int pageIndex = pages.Add(pageGo);
                    list.Add(pageIndex);
                    for (int c = 0; c < layout[p].Count; c++)
                    {
                        for (int k = 0; k < layout[p][c].Count; k++)
                        {
                            AddItem(layout[p][c][k], view.Tabs[a], pageGo.transform, pageIndex, invert, text, slider, xs[c], TopRow - layout[p][c][k].Row * RowStep, columnWidth);
                        }
                    }
                }
            }
            root.SetActive(false);
            Log(Level.Info, "mod menu built: " + view.Tabs.Count + " areas, " + (pages.Count - 1) + " area pages, " + bindings.Count + " rows");
        }

        void AddItem(ModMenuItem item, ModViewTab tab, Transform parent, int page, Transform invert, Transform text, Transform slider, float x, float y, int width)
        {
            if (item.Kind == ModMenuItemKind.SelectAll)
            {
                var all = new Binding { Page = page, All = tab };
                all.Row = MenuRow.Button(invert, parent, "NJM_SelectAll");
                all.Row.Column(x, y, width);
                all.Row.Click.Clicked = () => SelectAllClicked(tab);
                all.Row.Click.Hovered = over => SetStatus(over ? AutoPauseModMenuRules.SelectAllDescription : message);
                bindings.Add(all);
                return;
            }
            if (item.Kind == ModMenuItemKind.Header)
            {
                MenuRow header = MenuRow.Text(text, parent, "NJM_Header");
                header.Column(x, y, width);
                header.SetText(item.Header);
                return;
            }
            var b = new Binding { Page = page, Mod = item.Mod };
            if (item.Kind == ModMenuItemKind.Slider)
            {
                // The slider centred under the start of its switch's text, like the game's
                // Mausempfindlichkeit under its label.
                b.Slider = new MenuSlider(slider, parent, "NJM_Slider_" + item.Mod.Key, item.Mod.Options.Count - 1);
                b.Slider.Place(x + 90f, y);
                ModInfo mod = item.Mod;
                b.Slider.Changed = step => StepChosen(mod, step);
            }
            else
            {
                b.Row = MenuRow.Button(invert, parent, "NJM_Mod_" + item.Mod.Key);
                b.Row.Column(x, y, width);
                ModInfo mod = item.Mod;
                b.Row.Click.Clicked = () => Clicked(mod);
                b.Row.Click.Hovered = over => Hovered(mod, over);
            }
            bindings.Add(b);
        }

        void Clicked(ModInfo mod)
        {
            ModSettings settings = Settings.Current();
            string asked = confirming;
            confirming = null;
            string blocked = AutoPauseModMenuRules.Blocked(ModCatalog.Current, mod, settings);
            if (blocked != null) { SetStatus(message = blocked); return; }
            string value = AutoPauseModMenuRules.NextValue(mod, settings, Remembered(mod));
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
            message = refused != null ? "Not changed: " + refused : AutoPauseModMenuRules.SelectAllText(tab, Settings.Current()) + ". " + AutoPauseModMenuRules.BugsAppliesText;
            Log(Level.Info, "mod menu: fixes=" + value + (refused != null ? " refused: " + refused : ""));
            SetStatus(message);
            Refresh();
        }

        int Remembered(ModInfo mod)
        {
            int index;
            return listIndexes.TryGetValue(mod.Key, out index) ? index : mod.DefaultIndex;
        }

        // A step picked on the slider of a switch with a list (an hour, a room, a factor): applied
        // while its switch is on, remembered for the next switch-on otherwise.
        void StepChosen(ModInfo mod, int step)
        {
            int index = step + 1;
            if (index == Remembered(mod) && AutoPauseModMenuRules.ListIndex(mod, Settings.Current()) == index) { return; }
            listIndexes[mod.Key] = index;
            ModSettings settings = Settings.Current();
            if (!settings.IsActive(mod) || AutoPauseModMenuRules.ListIndex(mod, settings) == index) { Refresh(); return; }
            Change(mod, mod.Options[index].Value);
        }

        void Change(ModInfo mod, string value, bool lockedOff = false)
        {
            string refused = lockedOff ? Settings.ApplyWithLockedOff(mod.Key, value) : Settings.Apply(mod.Key, value);
            if (refused != null)
            {
                message = "Not changed: " + refused;
                Log(Level.Info, "mod menu: " + mod.Key + "=" + value + " refused: " + refused);
            }
            else
            {
                message = mod.Name + ": " + AutoPauseModMenuRules.Value(mod, Settings.Current()) + ". " + AutoPauseModMenuRules.AppliesText(mod.Applies);
                Log(Level.Info, "mod menu: " + mod.Key + "=" + value);
            }
            SetStatus(message);
            Refresh();
        }

        // Hovering a row shows why it is blocked, or its description; leaving it shows the last
        // result again.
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
                if (b.Row != null)
                {
                    b.Row.SetText(AutoPauseModMenuRules.RowText(b.Mod, settings, false));
                    b.Row.Blocked(blocked);
                }
                if (b.Slider != null)
                {
                    int index = AutoPauseModMenuRules.ListIndex(b.Mod, settings);
                    if (index > 0) { listIndexes[b.Mod.Key] = index; }
                    b.Slider.Step = Remembered(b.Mod) - 1;
                    b.Slider.Enabled = settings.IsActive(b.Mod);
                }
            }
        }
    }
}
