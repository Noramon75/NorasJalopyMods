using System;
using System.Collections.Generic;
using System.Linq;

namespace NorasJalopyMods
{
    // The tab follows the kind in the mod's file name (docs/architecture.md): Big → BigMods, Fix → Fix,
    // Qol → QualityOfLife, Eco → Economy, Cheat → Cheats, Gfx → Graphics, Sfx → Sound.
    // Debug holds the parts only the debug console build shows (ModInfo.DebugOnly); the app lists them on its page Debug.
    public enum ModTab { QualityOfLife, Cheats, Economy, Graphics, Fix, Sound, BigMods, Debug }

    public sealed class ModConflict
    {
        public ModConflict(string otherKey, string reason) { OtherKey = otherKey; Reason = reason; }
        public string OtherKey { get; }
        // Shown as "Not possible because <reason>".
        public string Reason { get; }
    }

    // The areas of the game the fixes are grouped by, in the order the app lists them (S.C.R.E.W.):
    // save game, menus, and story; car, driving, and parts; the remaining scripts; economy, items,
    // and the motel; world, routes, and borders. None for every mod that is not a bundled fix.
    public enum FixGroup { None, Save, Car, Remaining, Economy, World }

    // Colour of a three-way switch position: grey (the game's behavior), amber, green, red.
    public enum SwitchTone { Off, Partial, On, Red }

    public sealed class ModOption
    {
        public ModOption(string value, string label) { Value = value; Label = label; Position = -1; }

        // An option of a three-way switch: position 0 (left), 1 (middle), or 2 (right).
        public ModOption(string value, string label, int position, SwitchTone tone) : this(value, label)
        {
            Position = position;
            Tone = tone;
        }

        // Written to mods.ini.
        public string Value { get; }
        public string Label { get; }
        // -1 for a choice in a drop-down list.
        public int Position { get; }
        public SwitchTone Tone { get; }
        // The line below the option's own switch and the text behind its "?" (ModInfo.SwitchPerOption).
        public string Description { get; set; }
        public string Help { get; set; }
    }

    // When a change made while the game runs takes effect: at once, at the next scene (the next
    // load of the game or the title screen), or for what the game generates afterwards (routes,
    // shops, wrecks, the motel).
    public enum ModApplies { Now, NextScene, NextGeneration }

    // What a mod locks while it is on, per its value ("level": the chosen option, "1" for an on/off
    // mod, null when an option mod's value is unknown, which counts as the strictest level).
    // Locked mods are turned off and cannot be switched on; required ones are turned on and kept on.
    public sealed class ModLockRule
    {
        // (level, other key): the other mod has to be off.
        public Func<string, string, bool> Locks { get; set; } = (level, key) => false;
        // (level, other key, other value): whether that value of a mod with options is allowed;
        // null allows every value of a mod Locks leaves free.
        public Func<string, string, string, bool> AllowsValue { get; set; }
        // (level): the mods that have to be on.
        public Func<string, IList<string>> Requires { get; set; } = level => new string[0];
        // The question before the switch-on (ModCatalog.LockQuestion); null for the default.
        public string Question { get; set; }
        // (level before, level after): the question before a change from one level to another
        // while the mod stays on (Hard+ to Hard), or null to change without asking.
        public Func<string, string, string> ChangeQuestion { get; set; }
        // Asks before every switch-on, also when no other mod changes (the switch-on itself does
        // something the player has to agree to).
        public bool AlwaysAsks { get; set; }
        // The game applies the rule to mods.ini as it reads it (ModCatalog.Enforce): a hand-edited
        // file cannot turn a locked mod on.
        public bool Enforced { get; set; }
        // The debug console build's option that lifts the rule (ModKeys.TimeTrialAllowAll when null).
        public string LiftedBy { get; set; }
        // The app's sign next to the mods the rule locks or requires.
        public ModLockSign Sign { get; set; }
    }

    // Stopwatch: Time trial; HardLevel: Hard mode, the sign of its level (fire for Hard, explosion
    // for Hard+).
    public enum ModLockSign { Stopwatch, HardLevel }

    public sealed class ModInfo
    {
        public string Key { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public ModTab Tab { get; set; }
        // The game entity the mod acts on, as its folder in src/Game is shown ("Laika dealer").
        public string Category { get; set; }
        // Possible bugs or game breaks; the app shows a warning symbol.
        public bool Warning { get; set; }
        public string WarningText { get; set; }
        public IList<ModConflict> Conflicts { get; set; } = new List<ModConflict>();
        // Mods that have to be off while this one is on (Time trial): switching this one on turns
        // them off after a confirmation, and they cannot be switched on while it is on. One
        // direction only, unlike Conflicts: the locked mods never block this one. Lifted only by the debug
        // console build's option (ModKeys.TimeTrialAllowAll).
        public IList<string> Locks { get; set; } = new List<string>();
        // Mods that must be on while this one is on (Time trial needs Oil behaves more realistically): like Requires,
        // but the requirement is lifted with Locks (the debug console build's option), so the
        // required mod can be tested off.
        public IList<string> LockRequires { get; set; } = new List<string>();
        // Locks that depend on this mod's value (Hard mode and its levels) and can allow only some
        // values of another mod; null for a mod that locks nothing or only by Locks and
        // LockRequires (Rule turns those into a fixed rule).
        public ModLockRule LockRule { get; set; }
        // The lock rule the catalog applies: LockRule, or the fixed one of Locks and LockRequires.
        public ModLockRule Rule
        {
            get
            {
                if (LockRule != null) { return LockRule; }
                if (Locks.Count == 0 && LockRequires.Count == 0) { return null; }
                var locks = Locks;
                var requires = LockRequires;
                return new ModLockRule
                {
                    Locks = (level, key) => locks.Contains(key, StringComparer.OrdinalIgnoreCase),
                    Requires = level => requires,
                };
            }
        }
        // Mods that must be on while this one is set differently from the game
        // (Wrecks hold every engine part needs the wreck fix); the app switches them on and keeps them on.
        public IList<string> Requires { get; set; } = new List<string>();
        // Choices instead of on/off; the first one is the game's own behavior (mod off).
        public IList<ModOption> Options { get; set; } = new List<ModOption>();
        public bool HasOptions => Options.Count > 0;
        // The options are the three positions of a switch instead of a list.
        public bool ThreeWay => Options.Count == 3 && Options.All(o => o.Position >= 0);
        // Each option after the game's is a switch of its own with its own name, description, and
        // help (ModOption.Description, Help), and switching one on switches the others off (Hard and
        // Hard+): one mods.ini key, its options shown as competing mods.
        public bool SwitchPerOption { get; set; }
        // A switch plus a drop-down list: off = the first option (the game),
        // on = the option chosen in the list, which holds the other options.
        public bool SwitchWithList { get; set; }
        // The option a switch with a list starts at until another one is picked (null: the first
        // after the game's): the app's drop-down and the in-game slider.
        public string DefaultOption { get; set; }
        public int DefaultIndex
        {
            get
            {
                for (int i = 1; i < Options.Count; i++) { if (Options[i].Value == DefaultOption) { return i; } }
                return Math.Min(1, Options.Count - 1);
            }
        }
        // Steam achievements the mod prevents, endangers, or helps to get (null: none); the app shows
        // a trophy with this text as its tooltip: red for "Prevents: " and "Endangers: ", orange for
        // "May prevent: " (only under a condition the player can check, such as items still missing),
        // green for "Helps: " (a fix that makes an achievement reachable or count as it should).
        public string Achievements { get; set; }
        // More text behind a "?" next to the name (for example the default keys).
        public string Help { get; set; }
        // The switch shows the opposite of the mods.ini key: on = the game's behavior (key not
        // set), off = key set. Used where "on" is the natural default (Weather: "can occur").
        public bool Inverted { get; set; }
        // Mods of the same category with the same text here must not all be selected (with
        // Inverted: at least one switch stays on); the text is the reason shown and names the
        // group, so one category can hold several groups (Weather and Road in World).
        public string KeepOne { get; set; }
        // The place of a keep-one switch in its group (the game's id of the road quality or weather);
        // the switches of a group are listed by it, other mods by name.
        public int Order { get; set; }
        // When a change made in the running game takes effect (the in-game menu and the debug console
        // show it); the app's changes always take effect at the next game start.
        public ModApplies Applies { get; set; }
        // The area a fix switched with the others is listed under (ModView.FixGroups).
        public FixGroup Group { get; set; }
        // Set in the app only: the in-game mod menus leave it out (Radio plays your own music, whose track list
        // the app builds at Apply).
        public bool AppOnly { get; set; }
        // Changed in the app only: the in-game mod menus show it greyed with "Change it in the app."
        // (Hard mode, whose switch-on resets the save at the next load and whose levels have
        // different rules, so a run keeps the level it was started with).
        public bool AppSetOnly { get; set; }
        // The app shows a music source below the mod: a playlist file or a folder, from which it
        // writes the track list at Apply (Radio plays your own music).
        public bool MusicSource { get; set; }
        // Usable only while that mod is active, and switched off with it (Uncle knows it all with
        // Radio plays your own music); the app and the in-game menus show it below that mod (ModView), also when it
        // belongs to another category of the same tab.
        public string OnlyWith { get; set; }
        // Shown only in the debug console build (a part of a larger mod that switches it, which only
        // tests change alone): the release app and the release in-game menus leave it out (ModView).
        // The catalog, mods.ini, ModCatalog.Enforce, and the patcher treat it like any other mod in
        // both builds, so the release app still writes it as the rules of the other mods ask.
        public bool DebugOnly { get; set; }
    }
}
