using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolUncleRidesAlong: catalog entry (game side: Uncle/QolUncleRidesAlong.cs).
    internal static class QolUncleRidesAlongPatch
    {
        internal static readonly ModInfo Info = new ModInfo
        {
            Key = ModKeys.UncleRidesAlong, Name = "Uncle rides along", Tab = ModTab.QualityOfLife, Category = "Driving",
            Description = "After the story, the uncle sits in the passenger seat again. His suitcase there is hidden.",
            Help = "Only when the story was already finished when you loaded the game, so not on the morning right after his farewell. He is only shown: he does not talk, and the story stays finished.\n\nThe suitcase holds the uncle's letters; while it is hidden they cannot be read.",
            Achievements = "May prevent: the letter achievements (\"State Denial, August 1989\" ... \"Goodbye\", read the uncle's letter in each country) while diary stamps are still missing. After the story the letters are read at the suitcase on the passenger seat, which this mod hides.",
        };
    }
}
