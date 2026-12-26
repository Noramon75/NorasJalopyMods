using System.Collections.Generic;
using System.Linq;

namespace NorasJalopyMods.Core.Tests
{
    public class KeyBindingsFormatTests
    {
        static string[] Keys(Dictionary<string, string[]> keys, string id) => keys[id];

        [Fact]
        public void Defaults_are_the_users_keys_and_do_not_conflict()
        {
            var keys = KeyBindingsFormat.Defaults();
            Assert.Equal(KeyBindingsFormat.Actions.Length, keys.Count);
            Assert.Equal(new[] { "left shift", "" }, Keys(keys, "Run"));
            Assert.Equal("r", Keys(keys, "Radio")[0]);
            Assert.Equal("i", Keys(keys, "Ignition")[0]);
            Assert.Equal("j", Keys(keys, "Wipers")[0]);
            Assert.Equal("u", Keys(keys, "WiperSpray")[0]);
            Assert.Equal("k", Keys(keys, "InsertKey")[0]);
            Assert.Equal("z", Keys(keys, "Manual")[0]);
            Assert.Equal("h", Keys(keys, "Horn")[0]);
            Assert.Equal("t", Keys(keys, "DriverWindow")[0]);
            Assert.Equal("g", Keys(keys, "DriverDoor")[0]);
            Assert.Equal("f", Keys(keys, "Torch")[0]);
            // No default key is shared between two actions, but for the torch's on foot with the
            // hazard lights' in the car.
            var all = KeyBindingsFormat.Actions.Where(a => a.Id != "Torch").Select(a => Keys(keys, a.Id)[0]).ToList();
            Assert.Equal(all.Count, all.Distinct().Count());
            Assert.Empty(KeyBindingsFormat.Conflicts(keys));
        }

        [Fact]
        public void Action_ids_are_unique_and_every_default_is_a_valid_name()
        {
            Assert.Equal(KeyBindingsFormat.Actions.Length, KeyBindingsFormat.Actions.Select(a => a.Id).Distinct().Count());
            Assert.All(KeyBindingsFormat.Actions, a => Assert.True(KeyBindingsFormat.IsValidKeyName(a.DefaultKey)));
            Assert.All(KeyBindingsFormat.GameKeys, g => Assert.True(KeyBindingsFormat.IsValidKeyName(g.Key)));
        }

        [Fact]
        public void Format_and_parse_round_trip()
        {
            var keys = KeyBindingsFormat.Defaults();
            keys["Radio"] = new[] { "g", "f1" };
            keys["Run"] = new[] { "", "" };
            string text = KeyBindingsFormat.Format(keys);
            Assert.Contains("Radio=g,f1", text);
            Assert.Contains("Run=,", text);
            Assert.Contains("Wipers=j,", text);

            var back = KeyBindingsFormat.Parse(text.Split(new[] { "\r\n" }, System.StringSplitOptions.None));
            foreach (var pair in keys) { Assert.Equal(pair.Value, back[pair.Key]); }
        }

        [Fact]
        public void Parse_ignores_unknown_ids_and_invalid_lines_and_fills_in_defaults()
        {
            var keys = KeyBindingsFormat.Parse(new[]
            {
                "# comment", "", "Nonsense=x", "garbage", "=q", "Radio=G", "horn = f2 , ", "Lights=a,b,c", "Wipers=Left Shift,", "Ignition=x\ty,",
            });
            Assert.Equal(new[] { "g", "" }, keys["Radio"]);
            Assert.Equal(new[] { "f2", "" }, keys["Horn"]);
            Assert.Equal(new[] { "l", "" }, keys["Lights"]);          // three keys: line ignored
            Assert.Equal(new[] { "left shift", "" }, keys["Wipers"]);  // names are lower-cased
            Assert.Equal(new[] { "i", "" }, keys["Ignition"]);         // control character: line ignored
            Assert.False(keys.ContainsKey("Nonsense"));
            Assert.Equal(KeyBindingsFormat.Actions.Length, keys.Count);
        }

        [Fact]
        public void Overlap_rules()
        {
            Assert.True(KeyBindingsFormat.Overlap(KeyMode.OnFoot, KeyMode.OnFoot));
            Assert.True(KeyBindingsFormat.Overlap(KeyMode.InCar, KeyMode.DrivingOff));
            Assert.True(KeyBindingsFormat.Overlap(KeyMode.DrivingOn, KeyMode.InCar));
            Assert.True(KeyBindingsFormat.Overlap(KeyMode.Any, KeyMode.OnFoot));
            Assert.False(KeyBindingsFormat.Overlap(KeyMode.DrivingOff, KeyMode.DrivingOn));
            Assert.False(KeyBindingsFormat.Overlap(KeyMode.OnFoot, KeyMode.InCar));
            Assert.False(KeyBindingsFormat.Overlap(KeyMode.OnFoot, KeyMode.DrivingOn));
        }

        [Fact]
        public void Same_key_in_overlapping_modes_conflicts_but_on_foot_and_in_the_car_do_not()
        {
            var keys = KeyBindingsFormat.Defaults();
            keys["Radio"] = new[] { "l", "" };   // in the car vs Lights (in the car)
            var conflicts = KeyBindingsFormat.Conflicts(keys);
            Assert.Single(conflicts);
            Assert.Equal("l", conflicts[0].Key);
            Assert.Equal("Radio", conflicts[0].First);
            Assert.Equal("Lights", conflicts[0].Second);

            keys = KeyBindingsFormat.Defaults();
            keys["Wallet"] = new[] { "", "e" };  // second slot, same driving-off mode as Get out
            Assert.Single(KeyBindingsFormat.Conflicts(keys));

            keys = KeyBindingsFormat.Defaults();
            keys["Wallet"] = new[] { "j", "" };  // driving off vs Wipers (in the car, always): overlap
            Assert.Single(KeyBindingsFormat.Conflicts(keys));
        }

        [Fact]
        public void Sharing_a_key_across_modes_that_never_overlap_is_allowed()
        {
            var keys = KeyBindingsFormat.Defaults();
            keys["Run"] = new[] { "k", "" };     // on foot vs Insert the key (driving off)
            Assert.Empty(KeyBindingsFormat.Conflicts(keys));
            Assert.False(KeyBindingsFormat.Overlap(KeyMode.DrivingOff, KeyMode.DrivingOn));
        }

        [Fact]
        public void On_foot_key_does_not_clash_with_car_keys()
        {
            var keys = KeyBindingsFormat.Defaults();
            keys["Run"] = new[] { "r", "" };   // Radio's key, but in another mode
            Assert.Empty(KeyBindingsFormat.Conflicts(keys));
        }

        static string[] GameSlots()
        {
            var a = new string[30];
            for (int i = 0; i < a.Length; i++) { a[i] = ""; }
            return a;
        }

        [Fact]
        public void Current_game_keys_conflict_instead_of_the_defaults()
        {
            var a = GameSlots();
            a[19] = "c";                           // drop item, second key
            var conflicts = KeyBindingsFormat.Conflicts(KeyBindingsFormat.Defaults(), a);
            Assert.Single(conflicts);
            Assert.Equal("Wallet", conflicts[0].First);
            Assert.Equal("Drop item", conflicts[0].Second);
            // The default Q is no longer bound, so it is free.
            var keys = KeyBindingsFormat.Defaults();
            keys["Wallet"] = new[] { "q", "" };
            Assert.Empty(KeyBindingsFormat.Conflicts(keys, a));
        }

        [Fact]
        public void Current_game_keys_ignore_mouse_names_and_keep_modes()
        {
            var a = GameSlots();
            a[0] = "mouse 0";
            a[16] = "mouse 1";
            a[28] = "r";                           // crouch is on foot, Radio in the car: no conflict
            Assert.Empty(KeyBindingsFormat.Conflicts(KeyBindingsFormat.Defaults(), a));
            a[8] = "r";                            // accelerate: driving on overlaps the car
            Assert.Single(KeyBindingsFormat.Conflicts(KeyBindingsFormat.Defaults(), a));
        }

        [Fact]
        public void Game_keys_count_in_their_modes()
        {
            var keys = KeyBindingsFormat.Defaults();
            keys["Lights"] = new[] { "w", "" };   // accelerate (driving on) overlaps the car, always
            keys["Wallet"] = new[] { "a", "" };   // driving off: the game's strafe key is on foot (and steering is driving on) only
            keys["Radio"] = new[] { "1", "" };    // item 1 works in every mode
            var conflicts = KeyBindingsFormat.Conflicts(keys);
            Assert.Equal(2, conflicts.Count);
            Assert.Contains(conflicts, c => c.First == "Radio" && c.Second == "Item 1");
            Assert.Contains(conflicts, c => c.First == "Lights" && c.Second == "Accelerate");
        }

        [Fact]
        public void Pages_show_every_action_once_within_the_row_limit()
        {
            var ids = KeyBindingsFormat.PageColumns.SelectMany(p => p).SelectMany(c => c).ToList();
            Assert.Equal(KeyBindingsFormat.Actions.Select(a => a.Id).OrderBy(i => i), ids.OrderBy(i => i));
            Assert.All(KeyBindingsFormat.PageColumns.SelectMany(p => p), c => Assert.True(c.Length <= KeyBindingsFormat.MaxRows));
            Assert.Equal(KeyBindingsFormat.PageColumns.Length, KeyBindingsFormat.PageHeaders.Length);
            Assert.All(KeyBindingsFormat.PageHeaders, h => Assert.Equal(3, h.Length));
        }

        [Fact]
        public void Changed_names_the_actions_with_other_keys_and_copy_is_deep()
        {
            var before = KeyBindingsFormat.Defaults();
            var after = KeyBindingsFormat.Copy(before);
            Assert.Empty(KeyBindingsFormat.Changed(before, after));
            after["Radio"][0] = "g";
            after["Wipers"][1] = "f5";
            Assert.Equal("r", before["Radio"][0]);
            Assert.Equal(new[] { "Radio", "Wipers" }, KeyBindingsFormat.Changed(before, after));
        }

        // The key closes the door in driving mode too, so it may clash with the game's driving keys.
        [Fact]
        public void The_door_key_acts_in_every_driving_mode()
        {
            Assert.Equal(KeyMode.InCar, KeyBindingsFormat.Find("DriverDoor").Mode);
            var keys = KeyBindingsFormat.Defaults();
            keys["DriverDoor"] = new[] { "w", "" };
            Assert.Contains(KeyBindingsFormat.Conflicts(keys), c => c.First == "Driver's door" && c.Second == "Accelerate");
        }

        [Fact]
        public void Indicators_are_built_and_take_part_in_conflicts()
        {
            var keys = KeyBindingsFormat.Defaults();
            keys["IndicatorLeft"] = new[] { "l", "" };   // Lights' key
            var conflicts = KeyBindingsFormat.Conflicts(keys);
            Assert.Single(conflicts);
            Assert.Equal("l", conflicts[0].Key);
            Assert.True(KeyBindingsFormat.Find("IndicatorLeft").Built);
            Assert.True(KeyBindingsFormat.Find("IndicatorRight").Built);
        }
    }
}
