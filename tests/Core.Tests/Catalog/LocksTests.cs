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
            new ModInfo { Key = "Trial", Name = "Trial", Tab = ModTab.BigMods, Category = "World", Locks = new[] { "Fast", "Strong" } },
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
        public void Lifted_locks_let_the_locking_and_the_locked_mods_go_together()
        {
            Assert.Null(Catalog().BlockReason("Fast", new HashSet<string> { "Trial" }, true));
            Assert.Null(Catalog().LockedBy("Strong", new HashSet<string> { "Trial" }, true));
            Assert.Empty(Catalog().Violations(new HashSet<string> { "Trial", "Fast" }, true));
            Assert.Empty(Catalog().LockedOn("Trial", new HashSet<string> { "Fast", "Strong" }, true));
        }

        [Fact]
        public void With_the_option_the_locking_and_the_locked_mods_go_together()
        {
            var catalog = Catalog();
            ModSettings result;
            Assert.Null(new ModSettings(new[] { "Trial" }, false, timeTrialAllowAll: true).With(catalog, "Fast", "1", out result));
            Assert.Null(new ModSettings(new[] { "Fast" }, false, timeTrialAllowAll: true).WithLockedOff(catalog, "Trial", "1", out result));
            Assert.Equal(new[] { "Fast", "Trial" }, result.Selected.OrderBy(k => k));
            Assert.True(result.TimeTrialAllowAll);
        }

        [Fact]
        public void Debug_messages_alone_lift_nothing()
        {
            var catalog = Catalog();
            ModSettings result;
            var debug = new ModSettings(new[] { "Trial" }, true);
            Assert.False(debug.LocksLifted);
            Assert.Equal("Trial is on.", catalog.BlockReason("Fast", debug.Selected, debug.LocksLifted));
            Assert.NotNull(debug.With(catalog, "Fast", "1", out result));
            Assert.Single(catalog.LockedOn("Trial", new HashSet<string> { "Fast" }, debug.LocksLifted));
        }

        // The option exists only in the debug console build: its keys are read only there and
        // written only while on, so the release build neither reads nor writes it.
        [Fact]
        public void The_option_is_read_only_in_the_dev_build_and_written_only_while_on()
        {
            var values = SettingsFormat.Parse(new[] { ModKeys.TimeTrialAllowAll + "=1", ModKeys.DebugMessages + "=1" });
            Assert.False(ModSettings.FromValues(values, Catalog()).TimeTrialAllowAll);
            Assert.False(ModSettings.FromValues(values, Catalog()).LocksLifted);
            Assert.True(ModSettings.FromValues(values, Catalog(), devOptions: true).LocksLifted);
            Assert.False(ModSettings.FromValues(SettingsFormat.Parse(new[] { ModKeys.DebugMessages + "=1" }), Catalog(), devOptions: true).LocksLifted);

            Assert.DoesNotContain(ModKeys.TimeTrialAllowAll, new ModSettings(new[] { "Trial" }, true).Format(Catalog()));
            Assert.Contains(ModKeys.TimeTrialAllowAll + "=1", new ModSettings(new[] { "Trial" }, false, timeTrialAllowAll: true).Format(Catalog()));
        }

        [Fact]
        public void The_option_is_kept_by_a_changed_selection_and_a_saved_file()
        {
            var catalog = Catalog();
            ModSettings result;
            Assert.Null(new ModSettings(new[] { "Fast" }, false, timeTrialAllowAll: true).With(catalog, "Other", "1", out result));
            Assert.True(result.TimeTrialAllowAll);
            Assert.False(result.SameAs(new ModSettings(result.Selected, false)));
            using var dir = new TempDir();
            string file = dir.Sub("debug", "mods.ini");
            result.Save(file, catalog);
            Assert.True(ModSettings.Load(file, catalog, devOptions: true).TimeTrialAllowAll);
            Assert.False(ModSettings.Load(file, catalog).TimeTrialAllowAll);
        }

        [Fact]
        public void An_unknown_locked_mod_is_rejected()
        {
            Assert.Throws<ArgumentException>(() => new ModCatalog(new[] { new ModInfo { Key = "X", Name = "X", Locks = new[] { "Missing" } } }));
        }

        [Fact]
        public void Time_trial_locks_exactly_the_mods_that_block_a_record()
        {
            var trial = ModCatalog.Current.Find(ModKeys.TimeTrial);
            Assert.Equal(BigTimeTrialRules.BlockingKeys, trial.Locks);
            Assert.All(BigTimeTrialRules.BlockingKeys, k => Assert.Equal("Time trial is on.", ModCatalog.Current.BlockReason(k, new HashSet<string> { ModKeys.TimeTrial })));
        }

        static ModCatalog OilCatalog() => new ModCatalog(new[]
        {
            new ModInfo { Key = "Trial", Name = "Trial", Tab = ModTab.BigMods, Category = "World", Locks = new[] { "Time" }, LockRequires = new[] { "Oil" } },
            new ModInfo { Key = "Oil", Name = "Oil", Tab = ModTab.QualityOfLife, Category = "Car" },
            new ModInfo { Key = "Time", Name = "Time", Tab = ModTab.Graphics, Category = "World", Options = { new ModOption("game", "game"), new ModOption("12", "12:00") } },
        });

        [Fact]
        public void A_required_mod_is_switched_on_with_the_locking_mod_and_kept_on()
        {
            var catalog = OilCatalog();
            ModSettings on, result;
            Assert.Null(Settings().With(catalog, "Trial", "1", out on));
            Assert.Contains("Oil", on.Selected);
            Assert.Equal("required by Trial.", catalog.RequiredBy("Oil", on));
            Assert.Equal("required by Trial.", on.With(catalog, "Oil", "0", out result));
            Assert.Equal(new[] { "Trial needs Oil." }, catalog.Violations(new HashSet<string> { "Trial" }));
        }

        [Fact]
        public void A_locked_mod_with_options_is_reset_and_cannot_be_set()
        {
            var catalog = OilCatalog();
            ModSettings result;
            var set = Settings().With(catalog, "Time", "12", out result);
            Assert.Null(set);
            Assert.Equal(new[] { "Time" }, catalog.LockedOn("Trial", result.Selected).Select(m => m.Key));
            Assert.Null(result.WithLockedOff(catalog, "Trial", "1", out var trial));
            Assert.Equal("game", trial.Choice(catalog.Find("Time")));
            Assert.Contains("Oil", trial.Selected);
            Assert.Equal("Trial is on.", trial.With(catalog, "Time", "12", out _));
            Assert.NotEmpty(catalog.Violations(new HashSet<string> { "Trial", "Time", "Oil" }));
        }

        [Fact]
        public void The_option_lifts_the_requirement_too()
        {
            var catalog = OilCatalog();
            ModSettings result;
            var lifted = new ModSettings(new string[0], false, timeTrialAllowAll: true);
            Assert.Null(lifted.With(catalog, "Trial", "1", out result));
            Assert.DoesNotContain("Oil", result.Selected);
            Assert.Null(catalog.RequiredBy("Oil", result));
            Assert.Empty(catalog.Violations(result.Selected, true));
        }

        [Fact]
        public void The_question_does_not_list_the_mods_and_is_asked_only_when_others_change()
        {
            var catalog = OilCatalog();
            Assert.Equal("Trial may turn off some mods; turn it on?", ModCatalog.LockQuestion(catalog.Find("Trial")));
            Assert.True(catalog.ChangesOthers("Trial", new HashSet<string>()));
            Assert.True(catalog.ChangesOthers("Trial", new HashSet<string> { "Oil", "Time" }));
            Assert.False(catalog.ChangesOthers("Trial", new HashSet<string> { "Oil" }));
            Assert.False(catalog.ChangesOthers("Trial", new HashSet<string>(), true));
        }

        [Fact]
        public void Time_trial_requires_realistic_oil()
        {
            var trial = ModCatalog.Current.Find(ModKeys.TimeTrial);
            Assert.Equal(new[] { ModKeys.RealisticOil }, trial.LockRequires);
            Assert.Equal(new[] { "Time trial needs Oil behaves more realistically." }, ModCatalog.Current.Violations(new HashSet<string> { ModKeys.TimeTrial }));
            Assert.Empty(ModCatalog.Current.Violations(new HashSet<string> { ModKeys.TimeTrial }, true));
        }

        [Fact]
        public void Time_trial_resets_Fixed_time_of_day_and_keeps_the_allowed_cheats()
        {
            var catalog = ModCatalog.Current;
            ModSettings fixedTime, result;
            Assert.Null(new ModSettings(new string[0], false).With(catalog, ModKeys.FixedTime, "12", out fixedTime));
            Assert.Null(fixedTime.With(catalog, ModKeys.LaikaBerlin, "always", out fixedTime));
            Assert.Null(fixedTime.WithLockedOff(catalog, ModKeys.TimeTrial, "1", out result));
            Assert.Equal("game", result.Choice(catalog.Find(ModKeys.FixedTime)));
            Assert.Equal("always", result.Choice(catalog.Find(ModKeys.LaikaBerlin)));
            Assert.Contains(ModKeys.RealisticOil, result.Selected);
            Assert.Equal("Time trial is on.", result.With(catalog, ModKeys.FixedTime, "12", out _));
            Assert.Equal("Time trial is on.", result.With(catalog, ModKeys.InfiniteMoney, "1", out _));
        }
    }
}
