using System;

namespace NorasJalopyMods.Core
{
    // The one-time actions of one Apply, in a fixed order: Reset story first (it moves the save
    // home), then Port to city, so the chosen town wins and the story starts again from there.
    // Both change the save in memory and are written once, with one backup of the save as it was
    // before the first action.
    public static class OneTimeActions
    {
        public sealed class Outcome
        {
            public StoryReset.Result? Reset { get; internal set; }
            public CityPort.Result? Port { get; internal set; }
        }

        public static Outcome Run(string saveDir, string backupRoot, DateTime now, bool resetStory, int? portTo)
        {
            if (portTo.HasValue && (portTo.Value < 0 || portTo.Value >= CityPort.Towns.Length)) { throw new ArgumentOutOfRangeException(nameof(portTo)); }
            var outcome = new Outcome();
            SaveGame save = SaveGame.Load(saveDir);
            if (resetStory) { outcome.Reset = StoryReset.Apply(save); }
            if (portTo.HasValue) { outcome.Port = CityPort.Apply(save, portTo.Value); }
            SaveWriter.Write(save, backupRoot, now, Installer.GameRunning);
            return outcome;
        }
    }
}
