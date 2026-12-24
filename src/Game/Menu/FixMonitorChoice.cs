using UnityEngine;
using static NorasJalopyMods.ModLog;

namespace NorasJalopyMods
{
    // Fix: Monitor choice forgotten (key MonitorChoiceFix), docs/game/menu.md. The video options save the
    // chosen monitor (ES2 "newMonitorIndex") and give it to the engine (PlayerPrefs
    // "UnitySelectMonitor", which it reads at the start and when the resolution is set). On every
    // title screen MainMenuBook.SetLists writes its field newMonitorIndex there again, but nothing
    // ever loads the save entry into that field, so it is 0, the first monitor.
    public static class FixMonitorChoice
    {
        const string Key = "newMonitorIndex";
        static readonly ModSwitch on = new ModSwitch(ModKeys.MonitorChoiceFix);

        // Prefix of MainMenuBook.SetLists: the field gets the saved choice. The entry itself is left
        // alone, so a monitor that is away for a while is used again once it is back.
        public static void Load(MainMenuBook book)
        {
            if (!on.On || book == null || !ES2.Exists(Key)) { return; }
            int saved = ES2.Load<int>(Key), connected = Display.displays.Length;
            book.newMonitorIndex = FixMonitorChoiceRules.Index(saved, connected);
            Log(Level.Debug, "Monitor choice: monitor " + (book.newMonitorIndex + 1) + " (saved " + (saved + 1) + ", " + connected + " connected)");
        }
    }
}
