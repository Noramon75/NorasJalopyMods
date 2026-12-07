using System;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Weekdays (docs/game/world.md#weekdays): the weekday and the day counter (Director.daysPassed)
    // as "Monday (Day 1)" at the top right of the screen (drawn by MessageOverlay, above the clock of
    // Camera views: instruments) and in the travel book in place of its day line (RouteGenerator.mapDayText).
    // Display only: nothing of the game reads the weekday. The switch acts at once.
    public static class QolWeekdays
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.Weekdays);
        // The scene's Director, set by its WeekdayBook; null outside the game scene.
        static Director director;

        internal static bool On { get { return on.On; } }

        // Start of RouteGenerator.Start (the game scene): the book's text and the scene's Director.
        public static void Attach(RouteGenerator rg)
        {
            Director d = rg.GetComponent(typeof(Director)) as Director;
            if (d == null) { return; }
            director = d;
            d.gameObject.AddComponent(typeof(WeekdayBook));
        }

        // The line at the top right, or null while the mod is off or outside the game scene.
        internal static string Line()
        {
            if (!On || director == null) { return null; }
            return QolWeekdaysRules.Text(director.daysPassed);
        }

        // The travel book's day line: the game writes "Day N" (its own language) into mapDayText
        // when the day changes and after loading (Director.UpdateDayUIText, and once more 2.5 s
        // after a sleep). Once a second the line is set to the weekday text while the mod is on, and
        // back to the game's text (dayUI1, which the game keeps equal) when it is switched off.
        // At the game's size a long line ("Wednesday (Day 157)") reaches the page's right edge and
        // the note symbol there, so the line is drawn smaller while the mod is on.
        public class WeekdayBook : MonoBehaviour
        {
            const float BookScale = 0.85f;
            float next;
            bool changed;
            float gameSize = -1f;

            void Update()
            {
                float now = Time.realtimeSinceStartup;
                if (now < next) { return; }
                next = now + 1f;
                try { Refresh(); }
                catch (Exception e) { Log(Level.Error, "Weekdays: " + e.Message); }
            }

            void Refresh()
            {
                if (!On && !changed) { return; }
                Director d = GetComponent(typeof(Director)) as Director;
                RouteGenerator rg = GetComponent(typeof(RouteGenerator)) as RouteGenerator;
                TextMesh book = rg != null && rg.mapDayText != null ? rg.mapDayText.GetComponent(typeof(TextMesh)) as TextMesh : null;
                if (d == null || book == null) { return; }
                // The overlay draws the screen line; it may not exist yet when the mod is switched
                // on in the scene.
                if (On) { MessageOverlay.Ensure(); }
                string want;
                if (On) { want = QolWeekdaysRules.Text(d.daysPassed); }
                else
                {
                    UILabel game = d.dayUI1 != null ? d.dayUI1.GetComponent(typeof(UILabel)) as UILabel : null;
                    if (game == null) { return; }
                    want = game.text;
                }
                changed = On;
                if (gameSize < 0f) { gameSize = book.characterSize; }
                book.characterSize = On ? gameSize * BookScale : gameSize;
                if (book.text == want) { return; }
                book.text = want;
                Log(Level.Debug, "Weekdays: travel book reads " + want);
            }
        }
    }
}
