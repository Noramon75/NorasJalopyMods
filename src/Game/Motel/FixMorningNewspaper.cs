using System;
using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Fix: No newspaper in the morning (key MorningNewspaperFix), docs/game/motel.md. While the player
    // sleeps, BedLogic moves the town to the world's origin with everything that belongs to it. A
    // newspaper that was read and dropped belongs to nothing (ObjectPickup.ThrowLogic) and stays
    // behind, and one that was not touched keeps the evening's headline, which Newspaper.Start sets
    // once. With the fix the motel gets a fresh copy when the player wakes; its Start chooses the
    // headline of the morning. A newspaper the player has taken along stays the player's.
    public static class FixMorningNewspaper
    {
        static readonly ModSwitch on = new ModSwitch(ModKeys.MorningNewspaperFix);

        // An untouched, inactive copy at the newspaper's place, a part of the motel like it.
        static GameObject spare;
        static GameObject paper;
        static GameObject renewed;

        // Prefix of Newspaper.Start.
        public static void Appears(Newspaper news)
        {
            if (!on.On || news == null || news.motel == null || news.gameObject == renewed) { return; }
            try
            {
                Transform at = news.transform;
                GameObject copy = (GameObject)UnityEngine.Object.Instantiate(news.gameObject, at.position, at.rotation);
                copy.SetActive(false);
                copy.name = news.name;
                copy.transform.parent = at.parent;
                copy.transform.localPosition = at.localPosition;
                copy.transform.localRotation = at.localRotation;
                copy.transform.localScale = at.localScale;
                spare = copy;
                paper = news.gameObject;
            }
            catch (Exception e) { Log(Level.Warn, "Newspaper in the morning: " + e.Message); }
        }

        // Replaces mainMenu.WakeUpGeneric() at the end of a night.
        public static void WakeUp(mainMenu menu)
        {
            menu.WakeUpGeneric();
            if (!on.On || spare == null) { return; }
            // Still at its place: replaced, so its headline is the morning's.
            if (paper != null && paper.transform.parent == spare.transform.parent && (paper.transform.localPosition - spare.transform.localPosition).sqrMagnitude < 0.01f) { UnityEngine.Object.Destroy(paper); }
            renewed = spare;
            spare = null;
            paper = null;
            renewed.SetActive(true);
            Log(Level.Debug, "Newspaper in the morning: a new one at the motel");
        }
    }
}
