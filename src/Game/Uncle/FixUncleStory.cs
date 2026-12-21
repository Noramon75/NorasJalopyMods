using System.Collections;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Fix: Uncle's story skipped by leaving him (key UncleStoryFix), docs/game/uncle.md. The uncle is
    // one object of the scene; nothing about where he is goes into the save. After every load
    // BedLogic.WakeUpFromLoad puts him next to the car in whatever town the save is in, so a player
    // who drives on without him, sleeps, saves, and loads has him back, and the towns between lose
    // their story (motel talk, letter, stamp).
    //
    // The fix keeps the town where the uncle was last at the motel with the player. In memory it
    // changes when the car stops at a motel with him aboard (UncleLogic.CarStoppedAtMotel) and on
    // every morning after a night with him (BedLogic.UncleReadyForNextDay); a load starts it from the
    // save entry FixUncleStoryRules.Key, or from the save's town when the entry is missing (the game
    // as it is). The entry is written only with the game's own save (mainMenu.SaveData), so a load
    // without saving puts back both the town and the uncle's place. Outside that town he is parked below the map
    // (y -1000, as the game parks him) and counts as "at home" (UncleLogic.uncleAtHome: no boarding,
    // no speech): after a load (Scene1_Logic.Start, MotelLogic.WakeUpInTown), on arriving home
    // (HomeLogic.GateClose), and on a morning after a night without him in another town. When the car
    // reaches the motel of his town before 10:00 (MotelLogic.CarEnter), or after a night there, he stands where a load puts him, with the
    // join question of a loaded game, so the player picks him up. A new game deletes the entry, so
    // does the app's Reset story and Hard mode's reset; its Port to city keeps it. After the story
    // (uncleGoneForever) nothing is done.
    public static class FixUncleStory
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.UncleStoryFix);

        // The uncle's town of this session; -1 before the first load and after a new game. Static
        // fields outlive a scene load, so every load sets it afresh.
        static int town = -1;
        // Whether the save holds the entry: without it the uncle is kept away nowhere until a night
        // or a motel arrival with him, or the next save, sets his town.
        static bool known;

        // Postfix of Scene1_Logic.Start (every load, home or town): the town from the entry, or the
        // save's town without one; outside it the uncle is kept away.
        public static void Loaded(Scene1_Logic story)
        {
            if (!on.On) { town = -1; known = false; return; }
            if (story == null) { return; }
            int here = ES2.Exists("routeLevel") ? ES2.Load<int>("routeLevel") : 0;
            known = ES2.Exists(FixUncleStoryRules.Key);
            town = known ? ES2.Load<int>(FixUncleStoryRules.Key) : here;
            UncleLogic uncle = story.GetComponent(typeof(UncleLogic)) as UncleLogic;
            if (uncle == null || uncle.uncleGoneForever) { return; }
            KeepAway(uncle, here, "load");
        }

        // Postfix of mainMenu.SaveData (every save of the game, also "save and return home"): the
        // town goes into the save with everything else. With the fix off the entry goes: the uncle
        // travels as in the game then, and an old town would hide him once the fix is on again.
        public static void Saved(mainMenu menu)
        {
            if (!on.On)
            {
                town = -1;
                known = false;
                if (ES2.Exists(FixUncleStoryRules.Key)) { ES2.Delete(FixUncleStoryRules.Key); }
                return;
            }
            if (town < 0) { return; }
            if (!known || !ES2.Exists(FixUncleStoryRules.Key) || ES2.Load<int>(FixUncleStoryRules.Key) != town)
            {
                ES2.Save(town, FixUncleStoryRules.Key);
                Log(Level.Debug, "Uncle story: saved his town " + town);
            }
            known = true;
        }

        // Postfix of MotelLogic.WakeUpInTown: BedLogic.WakeUpFromLoad has just put him at the car.
        public static void WokeInTown(MotelLogic motel)
        {
            if (!on.On || motel == null) { return; }
            UncleLogic uncle = Scene.Uncle();
            if (uncle != null) { KeepAway(uncle, Town(motel.transform), "wake-up"); }
        }

        // Postfix of HomeLogic.GateClose: arriving home puts him at his place there.
        public static void Home(HomeLogic home)
        {
            if (!on.On) { return; }
            UncleLogic uncle = Scene.Uncle();
            if (uncle != null) { KeepAway(uncle, 0, "home"); }
        }

        // Prefix of UncleLogic.CarStoppedAtMotel (the car stopped at a motel in reach): with him
        // aboard this motel's town is his. Null: the game's coroutine runs.
        public static IEnumerator Arrived(UncleLogic uncle)
        {
            if (!on.On || uncle == null || uncle.uncleGoneForever || uncle.motel == null) { return null; }
            if (!uncle.uncleAtHome && uncle.isSat && uncle.transform.parent == uncle.uncleCarTransform) { Store(Town(uncle.motel.transform), "motel arrival"); }
            return null;
        }

        // Skip prefix of BedLogic.UncleReadyForNextDay (the morning; the game seats him in the car
        // wherever he is): after a night with him the town is his; after a night without him in
        // another town he is kept away instead of seated. True skips the game's method.
        public static bool Morning(BedLogic bed)
        {
            if (!on.On || bed == null) { return false; }
            UncleLogic uncle = Scene.Uncle();
            if (uncle == null || uncle.uncleGoneForever) { return false; }
            int here = bed.homeBed ? 0 : Town(bed.transform);
            if (WithPlayer(uncle))
            {
                Store(here, "night");
                return false;
            }
            if (FixUncleStoryRules.Hides(false, known, town, here))
            {
                Hide(uncle, "night without him in town " + here);
                return true;
            }
            // The player came too late to meet him the day before and slept in his town.
            if (!bed.homeBed && FixUncleStoryRules.WaitsHere(false, known, town, here, uncle.transform.position.y)) { ComeOut(uncle, bed, here, "morning"); }
            return false;
        }

        static bool WithPlayer(UncleLogic uncle)
        {
            Animator animator = uncle.GetComponent(typeof(Animator)) as Animator;
            bool bedTime = animator != null && animator.GetBool("bedTime");
            bool inCar = uncle.transform.parent == uncle.uncleCarTransform;
            return FixUncleStoryRules.WithPlayer(uncle.uncleAtHome, uncle.transform.position.y, bedTime, inCar, uncle.withinRangeOfMotel);
        }

        // Prefix of mainMenu.SaveAndReturnHome (the pause menu's Return home, the travel book's restart,
        // and Hard+'s total loss), before the save at home: an uncle who is with the player comes
        // along, so his town is Berlin again and the trip starts over with him.
        public static void ReturnsHome(mainMenu menu)
        {
            if (!on.On) { return; }
            UncleLogic uncle = Scene.Uncle();
            if (uncle == null) { return; }
            if (FixUncleStoryRules.ComesHome(uncle.uncleGoneForever, WithPlayer(uncle))) { Store(0, "return home"); }
        }

        // Postfix of MotelLogic.CarEnter (the car in the motel's parking): in his town the hidden
        // uncle comes out, but only before FixUncleStoryRules.LatestHour.
        public static void CarAtMotel(MotelLogic motel)
        {
            if (!on.On || motel == null) { return; }
            UncleLogic uncle = Scene.Uncle();
            if (uncle == null) { return; }
            int here = Town(motel.transform);
            float height = uncle.transform.position.y, hour = Hour();
            if (!FixUncleStoryRules.WaitsHere(uncle.uncleGoneForever, known, town, here, height)) { return; }
            if (!FixUncleStoryRules.PicksUp(uncle.uncleGoneForever, known, town, here, height, hour))
            {
                Log(Level.Debug, "Uncle story: arrived at " + hour.ToString("0.0") + " h in his town " + here + ", he comes out after a night");
                return;
            }
            BedLogic bed = motel.roomBeds == null || motel.roomBeds.Length == 0 || motel.roomBeds[0] == null ? null : motel.roomBeds[0].GetComponent(typeof(BedLogic)) as BedLogic;
            ComeOut(uncle, bed, here, "arrival at " + hour.ToString("0.0") + " h");
        }

        // The hour of the game's clock (0 without one, so he comes out).
        static float Hour()
        {
            RouteGenerator route = Scene.Route();
            Director director = route == null ? null : route.GetComponent(typeof(Director)) as Director;
            DNC_DayNight clock = director == null || director.dayNightCycle == null ? null : director.dayNightCycle.GetComponent(typeof(DNC_DayNight)) as DNC_DayNight;
            return clock == null ? 0f : clock.timeInHours;
        }

        // He stands where a load puts him, waiting to be asked along.
        static void ComeOut(UncleLogic uncle, BedLogic bed, int here, string when)
        {
            if (bed == null || bed.uncleLoadTransform == null) { Log(Level.Warn, "uncle story: no place for the uncle at the motel of town " + here); return; }
            uncle.transform.parent = null;
            uncle.transform.position = bed.uncleLoadTransform.position;
            uncle.transform.eulerAngles = bed.uncleLoadTransform.eulerAngles;
            uncle.uncleAtHome = true;
            // As after a load: the introduction with the join question runs again when the player
            // comes close (a declined question is asked again once the player has walked away).
            Scene1_Logic story = uncle.GetComponent(typeof(Scene1_Logic)) as Scene1_Logic;
            if (story != null) { story.standardUncleIntroductionFinished = false; }
            Log(Level.Info, "Uncle story: the uncle waits at the motel of town " + here + " (" + when + ")");
        }

        // Postfix of MainMenuClickers.EraseSaveData (a new game): the story starts at home again. Also
        // with the fix off, so a stale entry cannot hide him later.
        public static void Erase(MainMenuClickers clickers)
        {
            town = -1;
            known = false;
            if (ES2.Exists(FixUncleStoryRules.Key)) { ES2.Delete(FixUncleStoryRules.Key); }
        }

        static void KeepAway(UncleLogic uncle, int here, string when)
        {
            if (FixUncleStoryRules.Hides(uncle.uncleGoneForever, known, town, here)) { Hide(uncle, when + " in town " + here + ", he waits in town " + town); }
        }

        static void Hide(UncleLogic uncle, string why)
        {
            uncle.transform.parent = null;
            uncle.transform.position = new Vector3(0f, -1000f, 0f);
            uncle.uncleAtHome = true;
            uncle.isSat = false;
            Log(Level.Info, "Uncle story: the uncle is kept away (" + why + ")");
        }

        // His town from now on; the next save writes it.
        static void Store(int here, string when)
        {
            if (known && town == here) { return; }
            town = here;
            known = true;
            Log(Level.Debug, "Uncle story: his town is " + here + " (" + when + ")");
        }

        // The town of a hub object: Hub_CitySpawn.countryHUBCode of its root (0 without one).
        static int Town(Transform t)
        {
            Hub_CitySpawn hub = t == null ? null : t.root.GetComponent(typeof(Hub_CitySpawn)) as Hub_CitySpawn;
            return hub == null ? 0 : hub.countryHUBCode;
        }
    }
}
