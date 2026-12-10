using System;
using System.Collections.Generic;
using System.Linq;

namespace NorasJalopyMods.Core.Tests
{
    // Mods that have to be off while another one is on (ModInfo.Locks): Time trial.
    public class LocksTests
    {
        static ModCatalog Catalog() => new ModCatalog(new[]
        {
            new ModInfo { Key = "Trial", Name = "Trial", Tab = ModTab.QualityOfLife, Category = "Route", Locks = new[] { "Fast", "Strong" } },
            new ModInfo { Key = "Fast", Name = "Fast", Tab = ModTab.Cheats, Category = "Driving" },
            new ModInfo { Key = "Strong", Name = "Strong", Tab = ModTab.Cheats, Category = "Driving", Options = { new ModOption("game", "game"), new ModOption("2", "2x") } },
            new ModInfo { Key = "Other", Name = "Other", Tab = ModTab.Cheats, Category = "Driving" },
        });

        static ModSettings Settings(params string[] selected) => new ModSettings(selected, false);

        [Fact]
        public void A_locked_mod_is_blocked_while_the_locking_mod_is_on()
        {
            Assert.Equal("Trial is on.", Catalog().BlockReason("Fast", new HashSet<string> { "Trial" }));
            Assert.Equal("Trial is on.", Catalog().BlockReason("Strong", new HashSet<string> { "Trial" }));
            Assert.Null(Catalog().BlockReason("Other", new HashSet<string> { "Trial" }));
            Assert.Null(Catalog().BlockReason("Fast", new HashSet<string>()));
        }

        [Fact]
        public void The_locking_mod_itself_is_not_blocked_by_its_locked_mods()
        {
            Assert.Null(Catalog().BlockReason("Trial", new HashSet<string> { "Fast" }));
        }

        [Fact]
        public void Both_on_is_a_violation()
        {
            var violations = Catalog().Violations(new HashSet<string> { "Trial", "Fast" });
            Assert.Equal(new[] { "Trial + Fast: Fast has to be off while Trial is on." }, violations);
        }

        [Fact]
        public void LockedOn_lists_the_locked_mods_that_are_on()
        {
            Assert.Equal(new[] { "Fast", "Strong" }, Catalog().LockedOn("Trial", new HashSet<string> { "Fast", "Strong", "Other" }).Select(m => m.Key));
            Assert.Empty(Catalog().LockedOn("Trial", new HashSet<string> { "Other" }));
        }

        [Fact]
        public void With_refuses_the_locking_mod_while_a_locked_one_is_on()
        {
            ModSettings result;
            Assert.NotNull(Settings("Fast").With(Catalog(), "Trial", "1", out result));
            Assert.Null(result);
        }

        [Fact]
        public void With_refuses_a_locked_mod_while_the_locking_one_is_on()
        {
            ModSettings result;
            Assert.Equal("Trial is on.", Settings("Trial").With(Catalog(), "Fast", "1", out result));
        }

        [Fact]
        public void WithLockedOff_turns_the_locked_mods_off_and_the_locking_one_on()
        {
            var catalog = Catalog();
            var start = new ModSettings(new[] { "Fast", "Other" }, false, new Dictionary<string, string> { { "Strong", "2" } });
            ModSettings result;
            Assert.Null(start.WithLockedOff(catalog, "Trial", "1", out result));
            Assert.Equal(new[] { "Other", "Trial" }, result.Selected.OrderBy(k => k));
        }

        [Fact]
        public void Switching_the_locking_mod_off_leaves_the_locked_ones_off()
        {
            ModSettings result;
            Assert.Null(Settings("Trial").With(Catalog(), "Trial", "0", out result));
            Assert.Empty(result.Selected);
            Assert.Null(Catalog().BlockReason("Fast", result.Selected));
        }

        [Fact]
        public void Debug_messages_lift_the_lock()
        {
            Assert.Null(Catalog().BlockReason("Fast", new HashSet<string> { "Trial" }, true));
            Assert.Null(Catalog().LockedBy("Strong", new HashSet<string> { "Trial" }, true));
            Assert.Empty(Catalog().Violations(new HashSet<string> { "Trial", "Fast" }, true));
            Assert.Empty(Catalog().LockedOn("Trial", new HashSet<string> { "Fast", "Strong" }, true));
        }

        [Fact]
        public void With_debug_messages_the_locking_and_the_locked_mods_go_together()
        {
            var catalog = Catalog();
            ModSettings result;
            Assert.Null(new ModSettings(new[] { "Trial" }, true).With(catalog, "Fast", "1", out result));
            Assert.Null(new ModSettings(new[] { "Fast" }, true).WithLockedOff(catalog, "Trial", "1", out result));
            Assert.Equal(new[] { "Fast", "Trial" }, result.Selected.OrderBy(k => k));
        }

        [Fact]
        public void An_unknown_locked_mod_is_rejected()
        {
            Assert.Throws<ArgumentException>(() => new ModCatalog(new[] { new ModInfo { Key = "X", Name = "X", Locks = new[] { "Missing" } } }));
        }

        [Fact]
        public void The_question_names_the_mods_or_counts_them()
        {
            var catalog = Catalog();
            var on = catalog.LockedOn("Trial", new HashSet<string> { "Fast", "Strong" });
            Assert.Equal("Some mods have to be at their default for Trial (changed now: Fast, Strong). Turn on Trial and reset those mods?", ModCatalog.LockQuestion(catalog.Find("Trial"), on, 3));
            Assert.Contains("(changed now: 2 mods)", ModCatalog.LockQuestion(catalog.Find("Trial"), on, 1));
        }

        [Fact]
        public void The_question_names_an_inverted_switch_as_off()
        {
            var sun = new ModInfo { Key = "Weather.NoSun", Name = "Weather: Sun", Inverted = true };
            var trial = new ModInfo { Key = "Trial", Name = "Trial", Locks = new[] { "Weather.NoSun" } };
            Assert.Contains("(changed now: Weather: Sun off)", ModCatalog.LockQuestion(trial, new List<ModInfo> { sun }, 3));
        }

        [Fact]
        public void Time_trial_locks_exactly_the_mods_that_block_a_record()
        {
            var trial = ModCatalog.Current.Find(ModKeys.TimeTrial);
            Assert.Equal(BigTimeTrialRules.BlockingKeys, trial.Locks);
            Assert.All(BigTimeTrialRules.BlockingKeys, k => Assert.Equal("Time trial is on.", ModCatalog.Current.BlockReason(k, new HashSet<string> { ModKeys.TimeTrial })));
        }
    }
}
