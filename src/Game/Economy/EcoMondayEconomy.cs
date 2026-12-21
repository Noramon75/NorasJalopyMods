using System;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Economy changes on Mondays (docs/game/economy.md#economy-changes-on-mondays): the trip's economy
    // state (RouteGenerator.economyState) is rolled for a new game and when the day counter
    // (Director.daysPassed) turns to a Monday, and kept otherwise. A Monday's state is never the
    // old one (EcoMondayEconomyRules).
    //
    // The game rolls it (RouteGenerator.GenerateMarketEconomies) at the start of the game scene
    // unless the save holds "economyState" and the route level is not 0, so every start at home
    // rolls it. LoadLevel makes that condition see a route level other than 0, so a saved state is
    // always loaded; a new game has deleted the key and still rolls. NewDay sits where the game
    // counts a day: the night in a bed (BedLogic) and mainMenu.ReloadLevel1 (started by RestartDemo,
    // before its save at home), so the roll of a Monday is saved with that day. The pause menu's
    // "Return home" (SaveAndReturnHome alone) counts no day in the game; Fix: Returning home takes
    // no time adds its days through NewDay.
    //
    // Hard mode drives the same mechanism with its own period (BigHardMode.RotationDays: every 5
    // days in Hard, every 4 in Hard+, from day 1) and wins over the mod's Mondays. The states drawn
    // are 1 to 6 while Fix: Economy state 6 never rolled is on, else 1 to 5.
    //
    // Debug log: every day the game counts (rolled or kept), and a few seconds after each start of
    // the game scene the day, route level, state, and the saved state (EconomyLog).
    public static class EcoMondayEconomy
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.MondayEconomy);

        internal static bool On { get { return on.On || BigHardMode.On; } }

        // Who drives the change, for the log.
        static string Name { get { return BigHardMode.On ? "Hard mode economy rotation" : "Economy changes on Mondays"; } }

        // Days between changes: Hard mode's rotation, else a week.
        static int Period { get { return BigHardMode.On ? BigHardMode.RotationDays : EcoMondayEconomyRules.Week; } }

        static int LastState { get { return FixEconomyState6.On ? EcoMondayEconomyRules.LastWithState6 : EcoMondayEconomyRules.Last; } }

        // RouteGenerator.Start: the route level in "ES2.Exists(\"economyState\") && routeLevel != 0"
        // (read only when the save holds the key).
        public static int LoadLevel(int routeLevel)
        {
            if (!On) { return routeLevel; }
            Log(Level.Debug, Name + ": scene start, route level " + routeLevel + ", saved economy state "
                + Saved() + (routeLevel == 0 ? " kept at home (the game would roll)" : " loaded as in the game"));
            return routeLevel != 0 ? routeLevel : 1;
        }

        // BedLogic.Trigger, mainMenu.ReloadLevel1: the new value of daysPassed, before it is stored.
        public static int NewDay(int day)
        {
            if (!On) { return day; }
            try
            {
                RouteGenerator rg = Scene.Route();
                string weekday = QolWeekdaysRules.Weekday(day) + ", " + Source();
                if (rg == null) { Log(Level.Warn, Name + ": day " + day + " (" + weekday + "), no RouteGenerator"); return day; }
                int before = rg.economyState;
                int period = Period;
                if (!EcoMondayEconomyRules.IsChangeDay(day, period))
                {
                    Log(Level.Debug, Name + ": day " + day + " (" + weekday + "), economy state " + before + " stays");
                    return day;
                }
                int last = LastState;
                int next = EcoMondayEconomyRules.Next(before, UnityEngine.Random.Range(0, EcoMondayEconomyRules.Draws(before, last)), last);
                SetState(rg, next);
                Log(Level.Debug, Name + ": day " + day + " is a change day (every " + period + " days), economy state " + before + " -> " + rg.economyState
                    + " (rolled among 1 to " + last + ", never the old one)");
            }
            catch (Exception e) { Log(Level.Error, Name + ": " + e.Message); }
            return day;
        }

        // Where the day was counted, for the log: the coroutine that called NewDay (BedLogic's night
        // or mainMenu.ReloadLevel1).
        static string Source()
        {
            try
            {
                var frame = new System.Diagnostics.StackTrace().GetFrame(2);
                Type t = frame != null && frame.GetMethod() != null ? frame.GetMethod().DeclaringType : null;
                while (t != null && t.DeclaringType != null) { t = t.DeclaringType; }
                return t == null ? "unknown" : t.Name == "BedLogic" ? "night in a bed" : t.Name == "mainMenu" ? "mainMenu.ReloadLevel1" : t.Name == "FixReturnHome" ? "return home" : t.Name;
            }
            catch (Exception e) { return e.GetType().Name; }
        }

        // The state as RouteGenerator.GenerateMarketEconomies sets it after its draw: the number and
        // the state's tables (EconomyState1..6).
        static void SetState(RouteGenerator rg, int state)
        {
            rg.economyState = state;
            switch (state)
            {
                case 1: rg.EconomyState1(); break;
                case 2: rg.EconomyState2(); break;
                case 3: rg.EconomyState3(); break;
                case 4: rg.EconomyState4(); break;
                case 5: rg.EconomyState5(); break;
                case 6: rg.EconomyState6(); break;
            }
        }

        // Start of RouteGenerator.Start (SceneStart): the log a few seconds after the scene start.
        public static void Attach(RouteGenerator rg)
        {
            if (!On) { return; }
            rg.gameObject.AddComponent(typeof(EconomyLog));
        }

        static string Saved()
        {
            try { return ES2.Exists("economyState") ? ES2.Load<int>("economyState").ToString() : "none"; }
            catch (Exception e) { return e.GetType().Name; }
        }

        // Logs once, after the game's start coroutine (0.3 s) has loaded or rolled the state and the
        // save's day counter is read.
        public class EconomyLog : MonoBehaviour
        {
            const float Delay = 3f;
            float at = -1f;

            void Update()
            {
                float now = Time.realtimeSinceStartup;
                if (at < 0f) { at = now + Delay; return; }
                if (now < at) { return; }
                try
                {
                    RouteGenerator rg = GetComponent(typeof(RouteGenerator)) as RouteGenerator;
                    Director d = GetComponent(typeof(Director)) as Director;
                    if (rg != null && d != null)
                    {
                        Log(Level.Debug, Name + ": day " + d.daysPassed + " (" + QolWeekdaysRules.Weekday(d.daysPassed) + "), route level "
                            + rg.routeLevel + (rg.drivingTowardsHome ? " (home)" : " (out)") + ", economy state " + rg.economyState + ", saved " + Saved());
                    }
                }
                catch (Exception e) { Log(Level.Error, Name + ": " + e.Message); }
                Destroy(this);
            }
        }
    }
}
