using System;

namespace NorasJalopyMods.Core
{
    // The one-time actions of one Apply, in a fixed order: Reset story first (it moves the save
    // home), then Port to city, so the chosen town wins and the story starts again from there.
    // Both share one backup folder, which keeps the save as it was before the first action.
    public static class OneTimeActions
    {
        public sealed class Outcome
        {
            public StoryReset.Result? Reset { get; internal set; }
            public CityPort.Result? Port { get; internal set; }
        }

        public static Outcome Run(string saveDir, string backupRoot, DateTime now, bool resetStory, int? portTo)
        {
            var outcome = new Outcome();
            if (resetStory) { outcome.Reset = StoryReset.Run(saveDir, backupRoot, now); }
            if (portTo.HasValue) { outcome.Port = CityPort.Run(saveDir, backupRoot, now, portTo.Value); }
            return outcome;
        }
    }
}
