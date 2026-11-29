using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace NorasJalopyMods.Core
{
    public sealed class PatchException : Exception
    {
        public PatchException(string message) : base(message) { }
    }

    // Patches the ORIGINAL Assembly-UnityScript.dll of game 1.0 once with the hooks of all mods.
    // Every hook calls into NorasJalopyMods.Game, which decides from mods.ini whether to act, so
    // the result is the same for every mod selection (one known hash, PatchInfo.PatchedHash).
    // Architecture and the hook of each mod: docs/architecture.md.
    public static partial class GamePatcher
    {
        const string ModNamespace = "NorasJalopyMods.";

        // Expected number of sites per hook in game 1.0; any other count aborts the patch.
        internal static readonly Dictionary<string, int> ExpectedCounts = new Dictionary<string, int>
        {
            ["NoWear"] = 84,
            ["PriceInfo"] = 2,
            ["DoorIcons"] = 1,
            ["LootMarkers.Crate"] = 1,
            ["LootMarkers.LockedCrate"] = 1,
            ["LootMarkers.Wreck"] = 1,
            ["OpenDoors"] = 1,
            ["NoBorderSearch"] = 6,
            ["ExtraButtons.Prefix"] = 7,
            ["ExtraButtons.IgnitionHeld"] = 4,
            ["ExtraButtons.IgnitionReleased"] = 2,
            ["ExtraButtons.HornReleased"] = 2,
            ["ExtraButtons.WalkSpeed"] = 1,
            ["ExtraButtons.WiperSpray"] = 1,
            ["ExtraButtons.DriverDoor"] = 1,
            ["ExtraButtons.DriverWindow"] = 1,
            ["ExtraButtons.GetOut"] = 1,
            ["ExtraButtons.InsertKey"] = 1,
            ["ExtraButtons.DropButton"] = 9,
            ["ExtraButtons.Indicators"] = 1,
            ["SpongeUnlimited"] = 1,
            ["SuperCleaner"] = 20,
            ["RepairKitUnlimited"] = 1,
            ["TyreKitUnlimited"] = 1,
            ["TyreKitAlwaysRepairs"] = 1,
            ["Weather"] = 1,
            ["CarNeverDirty.Rate"] = 8,
            ["CarNeverDirty.Puddle"] = 8,
            ["CarNeverDirty.Load"] = 22,
            ["NoBorderFines.Driving"] = 2,
            ["NoBorderFines.Goods"] = 1,
            ["NoIllegalGoods.Compare"] = 6,
            ["NoIllegalGoods.Sign"] = 1,
            ["InfiniteMoney"] = 1,
            ["RepairedPartsValue"] = 2,
            ["SilentAlarmClock"] = 1,
            ["RemoveBackSeatBundle"] = 1,
            ["TyreKitAlwaysRepairs.Loose"] = 1,
            ["MirrorPosition"] = 1,
            ["ExtraButtons.IgnitionHovered"] = 1,
            ["RepairKits.Inspect"] = 1,
            ["IgnoreStolenGoods"] = 6,
            ["NoKarma"] = 1,
            ["ViewDistance"] = 1,
            ["NoDustClouds"] = 2,
            ["ThirdPerson"] = 1,
            ["PreCompile"] = 1,
            ["ExtraButtons.KeyChild"] = 1,
            ["SlopeAssist"] = 1,
            ["HighAcceleration.Push"] = 1,
            ["OdometerFix"] = 1,
            ["OdometerMapKm"] = 4,
            ["TyreKitAlwaysRepairs.Limit"] = 1,
            ["TyreKitAlwaysRepairs.Repaired"] = 1,
            ["SuperRepairKit"] = 1,
            ["SuperRepairKit.RackLevel"] = 1,
            ["SuperRepairKit.RackStep"] = 1,
            ["MotelRoom1A"] = 2,
            ["MotelGuestMoney"] = 1,
            ["MotelNeighbours"] = 1,
            ["ScrapyardParts"] = 1,
            ["ScrapyardGate"] = 1,
            ["WreckParts.Roll"] = 7,
            ["WreckParts.Tyres"] = 1,
            ["WreckBootFix"] = 9,
            ["Laika.SelectExtras"] = 1,
            ["Laika.SelectPaintDecals"] = 1,
            ["Laika.ExtrasGo"] = 1,
            ["Laika.PaintDecalsGo"] = 1,
            ["Laika.ComponentGo"] = 1,
            ["BorderAuto.Tick"] = 1,
            ["BorderAuto.EnsureRoute"] = 1,
            ["BorderAuto.Approach"] = 1,
            ["FourTyresPerKind.Prefix"] = 3,
            ["FourTyresPerKind.Count"] = 3,
            ["ShopsBuyEverything.Shop"] = 10,
            ["ShopsBuyEverything.Notepad"] = 5,
            ["ShopsBuyEverything.Director"] = 1,
            ["ShopsBuyEverything.BannedCard"] = 1,
            ["CloseOnDrivingOff"] = 1,
            ["InsertKey"] = 1,
            ["KeepItemsInCar"] = 1,
            ["WeightlessItems.Load"] = 68,
            ["WeightlessItems.Inventory"] = 40,
            ["WeightlessItems.Pickup"] = 8,
            ["WeightlessItems.Manual"] = 3,
            ["PaintWholeCar"] = 1,
            ["KeyMenu.Opened"] = 2,
            ["KeyMenu.Save"] = 2,
            ["KeyMenu.Discard"] = 2,
            ["KeyMenu.Reset"] = 2,
            ["ExtraButtons.PickUps"] = 1,
            ["BasketCollects.PickUp"] = 1,
            ["BasketCollects.Tick"] = 1,
            ["AutoIgnition"] = 1,
        };

        // Returns the patched DLL. original: bytes of the original DLL (hash checked);
        // modAssemblyPath: NorasJalopyMods.Game.dll, whose method signatures the hooks reference.
        public static byte[] Patch(byte[] original, string modAssemblyPath)
        {
            if (Hashes.Sha256(original) != PatchInfo.OriginalHash) { throw new PatchException("The input is not the original Assembly-UnityScript.dll of Jalopy 1.0."); }
            var counts = new Dictionary<string, int>();
            using (var game = AssemblyDefinition.ReadAssembly(new MemoryStream(original), new ReaderParameters { InMemory = true }))
            using (var mods = AssemblyDefinition.ReadAssembly(modAssemblyPath, new ReaderParameters { InMemory = true }))
            {
                if (mods.Name.Name != PatchInfo.ModAssemblyName) { throw new PatchException("Unexpected mod assembly " + mods.Name.Name + "."); }
                var module = game.MainModule;
                var refs = new ModReferences(module, mods.MainModule, game.Name.Name);

                // No Wear first: its sites are found by the original IL offsets.
                counts["NoWear"] = PatchNoWear(module, refs);
                counts["PriceInfo"] = PatchPriceInfo(module, refs.Get("PriceInfo", "Notepad"));
                counts["DoorIcons"] = Prefix(module, "EnvironmentDoors", "Update", refs.Get("DoorIcons", "Tick"));
                counts["LootMarkers.Crate"] = Prefix(module, "BoxLogic", "Update", refs.Get("LootMarkers", "Crate"));
                counts["LootMarkers.LockedCrate"] = Prefix(module, "padLock", "Update", refs.Get("LootMarkers", "LockedCrate"));
                // abandonCar.Start returns the coroutine; the prefix runs when the wreck starts.
                counts["LootMarkers.Wreck"] = Prefix(module, "abandonCar", "Start", refs.Get("LootMarkers", "Wreck"));
                counts["OpenDoors"] = Prefix(module, "EnvironmentDoors", "Trigger", refs.Get("OpenDoors", "Trigger"));
                counts["NoBorderSearch"] = PatchBorderSearch(module, refs.Get("BorderSearch", "Guard"));
                PatchExtraButtons(module, refs, counts);
                PatchCleaningAndRepairs(module, refs, counts);
                PatchWeatherAndDirt(module, refs, counts);
                PatchBorderMoneyAndComfort(module, refs, counts);
                PatchRepairsAndLoot(module, refs, counts);
                PatchDriving(module, refs, counts);
                PatchLaikaAndBorderAuto(module, refs, counts);
                PatchShops(module, refs, counts);
                PatchCarAutomation(module, refs, counts);
                PatchKeyMenu(module, refs, counts);

                foreach (var e in ExpectedCounts)
                {
                    int n;
                    counts.TryGetValue(e.Key, out n);
                    if (n != e.Value) { throw new PatchException($"{e.Key}: {n} sites instead of {e.Value}."); }
                }
                var output = new MemoryStream();
                game.Write(output);
                return output.ToArray();
            }
        }

        // References to methods of the mod assembly. Game types in their signatures (for example
        // ObjectPickup) must point to the game module's own definitions; an imported reference
        // would make the DLL reference itself.
        sealed class ModReferences
        {
            readonly ModuleDefinition module;
            readonly ModuleDefinition mods;
            readonly string gameAssembly;

            public ModReferences(ModuleDefinition module, ModuleDefinition mods, string gameAssembly)
            {
                this.module = module; this.mods = mods; this.gameAssembly = gameAssembly;
            }

            TypeReference Map(TypeReference t)
            {
                if (t.Scope is AssemblyNameReference a && a.Name == gameAssembly) { return module.GetType(t.FullName); }
                return module.ImportReference(t);
            }

            public MethodReference Get(string type, string method)
            {
                var typeDef = mods.GetType(ModNamespace + type) ?? throw new PatchException($"Mod type {type} missing.");
                var def = typeDef.Methods.SingleOrDefault(m => m.Name == method && m.IsPublic && m.IsStatic)
                    ?? throw new PatchException($"Mod method {type}.{method} missing.");
                var r = new MethodReference(def.Name, Map(def.ReturnType), module.ImportReference(def.DeclaringType)) { HasThis = false };
                foreach (var p in def.Parameters) { r.Parameters.Add(new ParameterDefinition(p.Name, p.Attributes, Map(p.ParameterType))); }
                return r;
            }
        }
    }
}
