using System;
using System.Collections.Generic;
using KeyChange = NorasJalopyMods.EcoLaikaFanRules.KeyChange;
using KeyOp = NorasJalopyMods.EcoLaikaFanRules.KeyOp;

namespace NorasJalopyMods
{
    // The rules of Restart story (docs/game/uncle.md#restart-story), engine-free for the tests and
    // the app: the points of a restart, what they buy, and the save entries a restart writes.
    //
    // Everything that can be picked has one index: the seven engine parts (in the order of
    // EcoLaikaFanRules.PartSlots), the six extras (EcoLaikaFanRules.Extras), and the permanent
    // upgrades. Only Hard and Hard+ have points and upgrades; on Normal the player keeps everything.
    internal static class AutoStoryRestartRules
    {
        internal const int Parts = 7;
        internal const int Extras = 6;
        internal const int FirstExtra = Parts;
        internal const int FirstUpgrade = Parts + Extras;
        internal const int MediumTyres = FirstUpgrade;
        internal const int HardTyres = FirstUpgrade + 1;
        internal const int Money2 = FirstUpgrade + 2;
        internal const int Money5 = FirstUpgrade + 5;
        internal const int Dash = FirstUpgrade + 6;
        internal const int Roof = FirstUpgrade + 7;
        internal const int Rack1 = FirstUpgrade + 8;
        internal const int Rack3 = FirstUpgrade + 10;
        internal const int Count = FirstUpgrade + 11;

        const int RoofExtra = FirstExtra;
        const int DashExtra = FirstExtra + 3;
        const int RackExtra = FirstExtra + 5;

        internal static readonly string[] Names =
        {
            "Engine", "Ignition coil", "Fuel tank", "Carburettor", "Air filter", "Water tank", "Battery",
            "Roof rack", "Bull bar", "Mud guards", "Digital dash", "Light rack", "Tool rack",
            "Medium tyres in Berlin", "Upgrade tyres in Berlin to hard",
            "Start money x2", "Upgrade start money to x3", "Upgrade start money to x4", "Upgrade start money to x5", "Digital dash", "Roof rack", "Tool rack level 1", "Upgrade tool rack to level 2", "Upgrade tool rack to level 3",
        };

        // Per permanent upgrade: its price and the first restart it can be bought at. That is the first
        // one with enough points, except for the tool rack's levels 1 and 3, which come one later.
        static readonly int[] Prices = { 2, 3, 2, 3, 4, 5, 4, 4, 2, 4, 7 };
        static readonly int[] From = { 4, 7, 4, 7, 10, 13, 10, 10, 5, 10, 20 };

        // The save entries of Hard and Hard+ (KeyIndex; Easy Save 2, one Int32 each): the
        // number of the finished story whose points are spent, and the permanent upgrades. Nothing
        // deletes them, neither a new game nor a reset.
        internal static readonly string[] UsedKeys = { "norasRestartH", "norasRestartHPlus" };
        internal static readonly string[] UpgradeKeys = { "norasUpgradesH", "norasUpgradesHPlus" };

        // The entries' place for Hard mode's level, -1 on Normal.
        internal static int KeyIndex(int level) { return level <= 0 ? -1 : level == 1 ? 0 : 1; }

        internal const string FinishedKey = "uncleStoryCompleted";

        // The permanent upgrades of one difficulty; the save entry holds tyres + 10 * dash + 100 * rack
        // + 1000 * roof rack + 10000 * start money.
        internal struct Upgrades
        {
            // The compound of the starter tyres in Berlin: 0 the game's, 1 medium, 2 hard.
            public int Tyres;
            public bool HasDash, HasRoof;
            public int Rack;
            // What the start money is raised by, in times the level's own: 0 to 4 for x1 to x5.
            public int Money;

            internal static Upgrades Decode(int value)
            {
                if (value < 0) { value = 0; }
                return new Upgrades { Tyres = Math.Min(value % 10, 2), HasDash = value / 10 % 10 > 0, Rack = Math.Min(value / 100 % 10, 3), HasRoof = value / 1000 % 10 > 0, Money = Math.Min(value / 10000, 4) };
            }

            internal int Encode() { return Tyres + (HasDash ? 10 : 0) + 100 * Rack + (HasRoof ? 1000 : 0) + 10000 * Money; }

            internal bool Covers(int upgrade)
            {
                if (upgrade <= HardTyres) { return Tyres >= upgrade - MediumTyres + 1; }
                if (upgrade <= Money5) { return Money >= upgrade - Money2 + 1; }
                if (upgrade == Roof) { return HasRoof; }
                return upgrade == Dash ? HasDash : Rack >= upgrade - Rack1 + 1;
            }

            internal Upgrades With(int upgrade)
            {
                Upgrades u = this;
                if (upgrade <= HardTyres) { u.Tyres = Math.Max(Tyres, upgrade - MediumTyres + 1); }
                else if (upgrade <= Money5) { u.Money = Math.Max(Money, upgrade - Money2 + 1); }
                else if (upgrade == Dash) { u.HasDash = true; }
                else if (upgrade == Roof) { u.HasRoof = true; }
                else { u.Rack = Math.Max(Rack, upgrade - Rack1 + 1); }
                return u;
            }
        }

        // The save and the car as the page finds them.
        internal sealed class State
        {
            // Hard mode's level (0 off, 1 Hard, 2 Hard+).
            public int Level;
            // Finished stories on this difficulty, and the one whose points are spent already.
            public int Finished, Used;
            public Upgrades Owned;
            // Per engine part and extra: whether the car has it.
            public readonly bool[] Fitted = new bool[FirstUpgrade];
            public int RackLevel;

            // A story that is finished again without having been played (the save editor) has none.
            public int Points { get { return Level > 0 && Finished > Used ? PointsOf(Finished) : 0; } }
        }

        // One point for the restarts 1 to 3, two for 4 to 6, and so on.
        internal static int PointsOf(int restart) { return restart <= 0 ? 0 : (restart + 2) / 3; }

        // The next restart with more points than this one.
        internal static int NextStep(int restart) { return 3 * PointsOf(restart) + 1; }

        internal static bool IsUpgrade(int item) { return item >= FirstUpgrade; }

        internal static int Price(int item) { return IsUpgrade(item) ? Prices[item - FirstUpgrade] : 1; }

        internal static int FirstRestart(int item) { return IsUpgrade(item) ? From[item - FirstUpgrade] : 1; }

        // Whether the page shows the item, on Normal none: a part or an extra the car has; the
        // permanent upgrades whatever they cost, of tyres, start money, and tool rack only the next
        // level, or the owned one when there is no next.
        internal static bool Listed(State state, int item)
        {
            if (state.Level <= 0) { return false; }
            return IsUpgrade(item) ? !LacksLevelBefore(state, item) && !Superseded(state, item) : state.Fitted[item];
        }

        // Tyres, start money, and tool rack are bought level by level, one level a restart.
        static bool HasLevelBefore(int upgrade) { return upgrade == HardTyres || (upgrade > Money2 && upgrade <= Money5) || upgrade > Rack1; }

        static bool LacksLevelBefore(State state, int upgrade) { return HasLevelBefore(upgrade) && !state.Owned.Covers(upgrade - 1); }

        // An owned level is replaced on the page by the next one.
        static bool Superseded(State state, int upgrade) { return upgrade + 1 < Count && HasLevelBefore(upgrade + 1) && state.Owned.Covers(upgrade); }

        // An upgrade the player owns, by what it is instead of what it is bought as.
        static string OwnedName(int upgrade)
        {
            if (upgrade == HardTyres) { return "Hard tyres in Berlin"; }
            if (upgrade >= Money2 && upgrade <= Money5) { return "Start money x" + (upgrade - Money2 + 2); }
            return upgrade > Rack1 ? "Tool rack level " + (upgrade - Rack1 + 1) : Names[upgrade];
        }

        internal static int Cost(bool[] picked)
        {
            int cost = 0;
            for (int i = 0; i < Count; i++) { if (picked[i]) { cost += Price(i); } }
            return cost;
        }

        internal static int Left(State state, bool[] picked) { return state.Points - Cost(picked); }

        // Why the item can never be picked at this restart, or null. The points are not part of it.
        internal static string Blocked(State state, bool[] picked, int item)
        {
            if (state.Level <= 0) { return HardHint; }
            if (IsUpgrade(item))
            {
                if (state.Owned.Covers(item)) { return "You already have this for good."; }
                if (LacksLevelBefore(state, item)) { return "Needs this first: " + OwnedName(item - 1) + "."; }
                return state.Finished < FirstRestart(item) ? "Available from restart " + FirstRestart(item) + "." : null;
            }
            if (!state.Fitted[item]) { return "Your car does not have this."; }
            Upgrades after = After(state, picked);
            if ((item == RoofExtra && after.HasRoof) || (item == DashExtra && after.HasDash) || (item == RackExtra && after.Rack >= state.RackLevel)) { return "It stays anyway, as a permanent upgrade."; }
            return null;
        }

        internal static Upgrades After(State state, bool[] picked)
        {
            Upgrades u = state.Owned;
            for (int i = FirstUpgrade; i < Count; i++) { if (picked[i]) { u = u.With(i); } }
            return u;
        }

        // A click on an item: picks it or drops it. An extra that a picked upgrade replaces goes.
        // Returns why nothing changed, or null.
        internal static string Toggle(State state, bool[] picked, int item)
        {
            if (picked[item]) { picked[item] = false; return null; }
            string blocked = Blocked(state, picked, item);
            if (blocked != null) { return blocked; }
            var next = (bool[])picked.Clone();
            next[item] = true;
            foreach (int extra in new[] { RoofExtra, DashExtra, RackExtra }) { if (next[extra] && Blocked(state, next, extra) != null) { next[extra] = false; } }
            if (Left(state, next) < 0) { return "Not enough points: this costs " + Price(item) + "."; }
            Array.Copy(next, picked, Count);
            return null;
        }

        // Checked again before the restart, whatever the page showed.
        internal static bool Valid(State state, bool[] picked)
        {
            if (picked == null || picked.Length != Count || Left(state, picked) < 0) { return false; }
            for (int i = 0; i < Count; i++) { if (picked[i] && Blocked(state, picked, i) != null) { return false; } }
            return true;
        }

        // Whether points are left that would still buy something, so the page asks once more.
        internal static bool AsksForLeft(State state, bool[] picked)
        {
            int left = Left(state, picked);
            for (int i = 0; i < Count; i++) { if (!picked[i] && Price(i) <= left && Blocked(state, picked, i) == null) { return true; } }
            return false;
        }

        // The money a run on Hard or Hard+ starts with: after a restart, Hard mode's reset, and a new
        // game (BigHardMode).
        internal static int StartMoney(int level, Upgrades owned)
        {
            return (level == 1 ? BigHardModeRules.HardMoney : BigHardModeRules.HardPlusMoney) * (1 + owned.Money);
        }

        // Whether boot, roof rack, baskets, and home storages are emptied.
        internal static bool EmptiesStorage(int level) { return level > 0; }

        // The dirt on the body, the wheels, and the windows; the game loads a missing entry as clean.
        internal static readonly string[] DirtKeys =
        {
            "frntDirt", "rearDirt", "frntlsideDirt", "frntrsideDirt", "rearlsideDirt", "rearrsideDirt",
            "doorlsideDirt", "doorlsideDirt2", "doorrsideDirt", "doorrsideDirt2",
            "flWheelDirt", "frWheelDirt", "rlWheelDirt", "rrWheelDirt",
            "frontWindowDirtRim", "frontWindowDirtWipers", "frontWindowDirtSmudge",
            "frontLeftWindowDirt", "frontRightWindowDirt", "rearLeftWindowDirt", "rearRightWindowDirt", "rearWindowDirt",
        };

        // The entries a restart writes after the game's own save at home. The car is washed, and the
        // replacement door, paint, and sticker stay, on every difficulty.
        internal static List<KeyChange> Changes(State state, bool[] picked)
        {
            var list = new List<KeyChange>();
            int index = KeyIndex(state.Level);
            if (index >= 0)
            {
                Upgrades after = After(state, picked);
                // The upgrades before the points count as spent: a write that fails in between costs nothing.
                list.Add(new KeyChange(UpgradeKeys[index], KeyOp.Int, after.Encode()));
                list.Add(new KeyChange(UsedKeys[index], KeyOp.Int, Math.Max(state.Used, state.Finished)));
                foreach (KeyChange k in EcoLaikaFanRules.ResetKeys()) { if (Resets(k.Key, picked)) { list.Add(k); } }
                list.Add(new KeyChange("savedStolenGoods", KeyOp.Delete, 0));
                int money = StartMoney(state.Level, after);
                list.Add(new KeyChange(EcoMoneyCentsRules.WholeKey, KeyOp.Int, money));
                list.Add(new KeyChange(EcoMoneyCentsRules.SaveKey, KeyOp.Int, EcoMoneyCentsRules.Encode(money, 0)));
            }
            foreach (string key in DirtKeys) { list.Add(new KeyChange(key, KeyOp.Delete, 0)); }
            list.Add(new KeyChange(FixUncleStoryRules.Key, KeyOp.Delete, 0));
            // Last: as long as the entry is there, the restart can be done again.
            list.Add(new KeyChange(FinishedKey, KeyOp.Delete, 0));
            return list;
        }

        // Whether an entry of the fan's reset goes too: the parts, wheels, and extras not picked.
        static bool Resets(string key, bool[] picked)
        {
            for (int i = 0; i < Parts; i++) { if (key.StartsWith(EcoLaikaFanRules.PartSlots[i], StringComparison.Ordinal)) { return !picked[i]; } }
            for (int i = 0; i < Extras; i++) { if (key.StartsWith(EcoLaikaFanRules.Extras[i], StringComparison.Ordinal)) { return !picked[FirstExtra + i]; } }
            foreach (string wheel in EcoLaikaFanRules.Wheels)
            {
                if (key.StartsWith(wheel + "Wheel", StringComparison.Ordinal) || key.StartsWith(wheel + "Compound", StringComparison.Ordinal) || key.StartsWith(wheel + "Tyre", StringComparison.Ordinal)) { return true; }
            }
            return false;
        }

        // ---- The texts of the page and the message ----

        internal const string Hint = "The uncle's story is over. You can restart it from the pause menu.";
        internal const string LeftQuestion = "Not all points are spent, and they will be lost. Click Restart again to go on.";
        internal const string HardHint = "There are special bonuses when playing on Hard or Hard+.";

        // Below the header of the parts or the extras without any.
        internal const string NoItems = "<none>";

        internal static string[] Intro(State state, bool[] picked)
        {
            string first = "The uncle is back and the trip starts again in Berlin.";
            if (state.Level <= 0) { return new[] { first, "You keep your money, your car, and everything in it and at home.", HardHint }; }
            return new[]
            {
                first + " Your money is reset to " + StartMoney(state.Level, After(state, picked)) + ".",
                "Your car loses its parts, tyres, and extras. The car's storage and your home storage are emptied.",
                "This is restart " + Math.Max(1, state.Finished) + " on this difficulty. Points buy what you take along, and permanent upgrades.",
            };
        }

        // name: what is fitted, in the game's language, or null.
        internal static string RowText(State state, bool[] picked, int item, string name)
        {
            // Two spaces are about as wide as the X, so the names line up.
            string text = (picked[item] ? "[70d070][X][-] " : "[  ] ") + Names[item];
            if (!string.IsNullOrEmpty(name)) { text += ": " + name; }
            if (!IsUpgrade(item)) { return text; }
            if (state.Owned.Covers(item)) { return OwnedName(item) + ": yours"; }
            return text + " (" + Price(item) + " points)";
        }

        internal static string Describe(State state, int item)
        {
            if (item == MediumTyres || item == HardTyres) { return "The tyres in your garage in Berlin are " + (item == HardTyres ? "hard" : "medium") + " road tyres in every run on this difficulty. They do not count for the achievement Purist."; }
            if (item >= Money2 && item <= Money5)
            {
                return "You start every run on this difficulty with " + StartMoney(state.Level, new Upgrades().With(item)) + " instead of " + StartMoney(state.Level, new Upgrades()) + ".";
            }
            if (IsUpgrade(item)) { return "On your car in every run on this difficulty. Rules out the achievement Purist."; }
            return "Stays on your car in its present condition. Costs 1 point.";
        }

        internal static string PointsText(State state, bool[] picked)
        {
            return "Points left: " + Left(state, picked) + " of " + state.Points;
        }

        internal static string NextPointsText(State state)
        {
            int next = NextStep(state.Finished);
            return "After " + next + (next == 1 ? " completed story" : " completed stories") + " you get " + PointsOf(next) + (PointsOf(next) == 1 ? " point." : " points.");
        }
    }
}
