using System.IO;
using System.Linq;

namespace NorasJalopyMods.Core.Tests
{
    // Hard mode's reset: the marker rule (BigHardModeRules), the app's marker write
    // (HardModeMarker), and the save keys the game's reset writes.
    public class BigHardModeResetTests
    {
        const string H = BigHardModeRules.Hard, HP = BigHardModeRules.HardPlus;

        [Theory]
        [InlineData("game", H, "Write")]
        [InlineData("game", HP, "Write")]
        [InlineData("", H, "Write")]
        [InlineData(null, HP, "Write")]
        [InlineData("extreme", H, "Write")]   // an unknown value counts as off
        [InlineData(H, HP, "Write")]          // Hard to Hard+ resets too
        [InlineData("HARD", HP, "Write")]
        [InlineData(HP, H, "Keep")]           // Hard+ to Hard keeps the save
        [InlineData(H, H, "Keep")]
        [InlineData(HP, HP, "Keep")]
        [InlineData(H, "game", "Delete")]
        [InlineData(HP, "", "Delete")]
        [InlineData("game", "game", "Delete")]
        public void Switching_on_or_up_writes_the_marker_and_switching_off_deletes_it(string before, string after, string step)
        {
            Assert.Equal(step, BigHardModeRules.MarkerAction(before, after).ToString());
        }

        [Fact]
        public void The_marker_is_pending_with_any_pending_line()
        {
            Assert.True(BigHardModeRules.ParseMarker(BigHardModeRules.FormatMarker(H)));
            Assert.True(BigHardModeRules.ParseMarker(BigHardModeRules.FormatMarker(HP)));
            Assert.True(BigHardModeRules.ParseMarker("pending=garbage"));
            Assert.True(BigHardModeRules.ParseMarker("# x\npending="));
            Assert.False(BigHardModeRules.ParseMarker(""));
            Assert.False(BigHardModeRules.ParseMarker(null));
            Assert.False(BigHardModeRules.ParseMarker("# pending=hard\nother=1"));
            Assert.StartsWith("#", BigHardModeRules.FormatMarker(H));
            Assert.Contains("pending=hardplus", BigHardModeRules.FormatMarker(HP));
        }

        static ModSettings At(string level)
        {
            var choices = new System.Collections.Generic.Dictionary<string, string>();
            if (level != null) { choices[ModKeys.HardMode] = level; }
            return new ModSettings(new[] { ModKeys.PreCompile }, false, choices);
        }

        [Fact]
        public void Applying_writes_and_deletes_the_marker_next_to_mods_ini()
        {
            using var dir = new TempDir();
            var paths = new AppPaths(dir.Sub("appdata"));
            var catalog = ModCatalog.Current;
            Assert.Equal(Path.Combine(paths.Root, "hardmode-reset.txt"), paths.HardModeResetFile);

            HardModeMarker.SaveSettings(At(null), catalog, paths);
            Assert.False(HardModeMarker.Pending(paths));
            HardModeMarker.SaveSettings(At(H), catalog, paths);
            Assert.True(HardModeMarker.Pending(paths));
            Assert.True(BigHardModeRules.ParseMarker(File.ReadAllText(paths.HardModeResetFile)));
            // Hard to Hard+ writes it for Hard+; Hard+ to Hard keeps the pending reset as it is.
            HardModeMarker.SaveSettings(At(HP), catalog, paths);
            Assert.Contains("pending=hardplus\r", File.ReadAllText(paths.HardModeResetFile));
            HardModeMarker.SaveSettings(At(H), catalog, paths);
            Assert.Contains("pending=hardplus\r", File.ReadAllText(paths.HardModeResetFile));
            // Off drops it; on again (no game start in between) writes one marker again.
            HardModeMarker.SaveSettings(At("game"), catalog, paths);
            Assert.False(HardModeMarker.Pending(paths));
            HardModeMarker.SaveSettings(At(HP), catalog, paths);
            Assert.True(HardModeMarker.Pending(paths));
            Assert.Single(Directory.GetFiles(paths.Root, "hardmode-*"));
            // After the game consumed it, Hard+ to Hard does not write a new one, Hard to Hard+ does.
            File.Delete(paths.HardModeResetFile);
            HardModeMarker.SaveSettings(At(H), catalog, paths);
            Assert.False(HardModeMarker.Pending(paths));
            HardModeMarker.SaveSettings(At(HP), catalog, paths);
            Assert.True(HardModeMarker.Pending(paths));
            File.Delete(paths.HardModeResetFile);
            HardModeMarker.SaveSettings(At(H), catalog, paths);
            // All mods off deletes a pending one.
            HardModeMarker.SaveSettings(At("game"), catalog, paths);
            HardModeMarker.SaveSettings(At(H), catalog, paths);
            Assert.True(HardModeMarker.Pending(paths));
            HardModeMarker.SaveSettings(new ModSettings(new string[0], false), catalog, paths);
            Assert.False(HardModeMarker.Pending(paths));
        }

        [Fact]
        public void A_failed_mods_ini_write_leaves_the_marker_untouched()
        {
            using var dir = new TempDir();
            var paths = new AppPaths(dir.Sub("appdata"));
            var catalog = ModCatalog.Current;
            // mods.ini cannot be written where a folder of that name stands.
            Directory.CreateDirectory(paths.ModSettingsFile);
            Assert.ThrowsAny<System.Exception>(() => HardModeMarker.SaveSettings(At(H), catalog, paths));
            Assert.False(HardModeMarker.Pending(paths));

            Directory.Delete(paths.ModSettingsFile);
            HardModeMarker.SaveSettings(At(H), catalog, paths);
            File.Delete(paths.ModSettingsFile);
            Directory.CreateDirectory(paths.ModSettingsFile);
            Assert.ThrowsAny<System.Exception>(() => HardModeMarker.SaveSettings(At("game"), catalog, paths));
            Assert.True(HardModeMarker.Pending(paths));
        }

        [Fact]
        public void The_status_line_knows_when_apply_starts_a_reset()
        {
            Assert.True(HardModeMarker.StartsReset(At(null), At(H)));
            Assert.True(HardModeMarker.StartsReset(null, At(HP)));
            Assert.True(HardModeMarker.StartsReset(At(H), At(HP)));
            Assert.False(HardModeMarker.StartsReset(At(HP), At(H)));
            Assert.False(HardModeMarker.StartsReset(At(H), At(null)));
        }

        [Theory]
        [InlineData(H, 100)]
        [InlineData(HP, 50)]
        public void The_reset_writes_the_car_story_traffic_and_money(string level, int money)
        {
            var keys = BigHardModeRules.ResetKeys(level, money);
            // Laika fan's fresh Laika is part of it, unchanged.
            foreach (var k in EcoLaikaFanRules.ResetKeys()) { Assert.Contains(keys, x => x.Key == k.Key && x.Op == k.Op && x.Value == k.Value); }
            foreach (string dirt in BigHardModeRules.DirtKeys) { Assert.Contains(keys, x => x.Key == dirt && x.Op == EcoLaikaFanRules.KeyOp.Delete); }
            Assert.Equal(22, BigHardModeRules.DirtKeys.Length);
            void Has(string key, EcoLaikaFanRules.KeyOp op, int value = 0) => Assert.Single(keys, x => x.Key == key && x.Op == op && x.Value == value);
            Has("uncleStoryCompleted", EcoLaikaFanRules.KeyOp.Delete);
            Has("uncleTutorialCompleted", EcoLaikaFanRules.KeyOp.Bool, 1);
            Has("routeLevel", EcoLaikaFanRules.KeyOp.Int, 0);
            Has("hubSpawn.txt", EcoLaikaFanRules.KeyOp.Delete);
            Has("economyState", EcoLaikaFanRules.KeyOp.Delete);
            Has("savedStolenGoods", EcoLaikaFanRules.KeyOp.Delete);
            // Hard+ holds the traffic at its maximum; Hard leaves the player's setting.
            Assert.Equal(level == HP, keys.Any(x => x.Key == "aiCount"));
            if (level == HP) { Has("aiCount", EcoLaikaFanRules.KeyOp.Int, 4); }
            Has("moneyAmount", EcoLaikaFanRules.KeyOp.Int, money);
            Has("norasMoneyInCents", EcoLaikaFanRules.KeyOp.Int, money * 100);
            // The level goes into the save, so a save put back from before the reset is reset again.
            Has(BigHardModeRules.SaveMarkKey, EcoLaikaFanRules.KeyOp.Int, level == HP ? 2 : 1);
            // Every key once, so the order of the writes cannot undo one.
            Assert.Equal(keys.Count, keys.Select(k => k.Key).Distinct().Count());
        }

        [Fact]
        public void The_reset_keeps_progress_counters_settings_and_statistics()
        {
            var keys = BigHardModeRules.ResetKeys(H, 100).Select(k => k.Key).ToList();
            string[] kept =
            {
                "odometerTotalDistance", "daysPassed", "stampSave0", "stampSave5", "gerGoodTracker", "turkGoodTracker",
                "footStepsCounter", "fuelUsedStats", "tyrePoppedStats", "topSpeedStats", "repairKitsUsedStats", "cleanedTimes",
                "keyboardInputs.txt", "plateStringID", "plateStringIDDate", "alarmSilent", "shopIsWelcomed", "norasCockpit", "norasCameraView",
                "inventorySave.txt", "lookInvert", "mouseSensitivity", "qualitySetting",
            };
            foreach (string key in kept) { Assert.DoesNotContain(key, keys); }
        }

        [Fact]
        public void The_home_storage_flags_are_the_five_shelves()
        {
            Assert.Equal(5, BigHardModeRules.HomeStorageFlags.Length);
            Assert.All(BigHardModeRules.HomeStorageFlags, f => Assert.StartsWith(BigHardModeRules.InventoryFile + "?tag=home", f));
        }

        [Theory]
        // mark in the save, level, may be played
        [InlineData(0, H, false)]     // no mark: put back from before the reset
        [InlineData(0, HP, false)]
        [InlineData(1, H, true)]
        [InlineData(1, HP, false)]    // a Hard save while Hard+ is on
        [InlineData(2, HP, true)]
        [InlineData(2, H, true)]      // Hard+ to Hard keeps the save
        [InlineData(0, "game", true)] // Hard mode off checks nothing
        public void A_save_is_played_on_only_with_its_level_or_a_higher_one(int mark, string level, bool covered)
        {
            Assert.Equal(covered, BigHardModeRules.SaveMarkCovers(mark, level));
        }

        [Theory]
        // before, after, question: none, the reset's, or the one of Hard+ to Hard
        [InlineData(H, HP, "reset")]
        [InlineData(HP, H, "down")]
        [InlineData(H, H, null)]
        [InlineData("game", H, null)]   // a switch-on asks the rule's Question instead
        [InlineData(HP, "game", null)]
        public void A_change_of_level_asks_its_own_question(string before, string after, string expected)
        {
            string question = BigHardModeRules.ChangeQuestion(before, after);
            string want = expected == "reset" ? BigHardModeRules.ResetQuestion : expected == "down" ? BigHardModeRules.ToHardQuestion : null;
            Assert.Equal(want, question);
        }

        [Fact]
        public void A_run_starts_with_the_levels_money_times_the_upgrade()
        {
            Assert.Equal(100, AutoStoryRestartRules.StartMoney(1, new AutoStoryRestartRules.Upgrades()));
            Assert.Equal(50, AutoStoryRestartRules.StartMoney(2, new AutoStoryRestartRules.Upgrades()));
            Assert.Equal(250, AutoStoryRestartRules.StartMoney(2, new AutoStoryRestartRules.Upgrades { Money = 4 }));
        }
    }
}
