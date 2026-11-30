using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // Wear categories; the index is passed to the game side (NorasJalopyMods.CheatNoWearAndDrain) and selects
    // the key in ModKeys.NoWear.
    internal enum NoWearCategory { Tyres, FuelAndOil, Water, Parts, Battery }

    // One consumption or wear update in the original game 1.0 DLL: the arithmetic instruction
    // (sub, once add) whose result is stored into the field named in the comment.
    internal sealed class NoWearSite
    {
        public NoWearSite(int fileOffset, int methodRid, int ilOffset, int opCode, NoWearCategory category)
        {
            FileOffset = fileOffset; MethodRid = methodRid; ILOffset = ilOffset; OpCode = opCode; Category = category;
        }

        // Absolute offset of the opcode byte in the original file (used to undo the 1.1 byte patch).
        public int FileOffset { get; }
        // MethodDef row id and IL offset of the instruction in the original file.
        public int MethodRid { get; }
        public int ILOffset { get; }
        // 0x59 sub, 0x58 add.
        public int OpCode { get; }
        public NoWearCategory Category { get; }
    }

    // App side of CheatNoWearAndDrain: catalog entries and patch sites (game side:
    // Car/CheatNoWearAndDrain.cs, the float "sub" sites call Shared/Hooks/WearSites).
    // The 80 No Wear sites, taken from version 1.2.1. Categories by field and method: tyre
    // durability, potholes, and skidding are Tyres; collisions and the engine, carburettor, and
    // air filter durability are Parts.
    internal static class CheatNoWearAndDrainPatch
    {
        internal static readonly ModInfo[] Infos =
        {
                new ModInfo
                {
                    Key = ModKeys.NoWearParts, Name = "No engine wear or window cracks", Tab = ModTab.Cheats, Category = "Wear & consumption",
                    Description = "Prevents engine part wear and window cracks from crashes.",
                    Help = "Protected parts: engine block, carburettor, air filter, fuel tank, water tank, ignition coil, and battery. Crashes also do not crack the windows.",
                },
                new ModInfo
                {
                    Key = ModKeys.NoWearTyres, Name = "No tyre wear", Tab = ModTab.Cheats, Category = "Wear & consumption",
                    Description = "Prevents tyre wear.",
                },
                new ModInfo
                {
                    Key = ModKeys.NoDrainFuelAndOil, Name = "Unlimited fuel and oil", Tab = ModTab.Cheats, Category = "Wear & consumption",
                    Description = "Prevents fuel consumption and keeps the fuel-oil mix unchanged.",
                    Achievements = "Prevents: Rite of passage (run out of fuel).",
                },
                new ModInfo
                {
                    Key = ModKeys.NoDrainWater, Name = "Unlimited water", Tab = ModTab.Cheats, Category = "Wear & consumption",
                    Description = "Prevents water loss from the washer spray and from leaks.",
                },
                new ModInfo
                {
                    Key = ModKeys.NoDrainBattery, Name = "Unlimited battery charge", Tab = ModTab.Cheats, Category = "Wear & consumption",
                    Description = "Prevents the battery from losing charge.",
                },
        };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["NoWear"] = 84,
        };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // No Wear first: its sites are found by the original IL offsets.
            counts["NoWear"] = PatchNoWear(module, refs);
        }

        // Each site: "sub" (once "add") -> "ldc.i4 <category>; call WearSites.SubF/SubI/AddF". The
        // field stored right after the site gives the type (float or int).
        internal static int PatchNoWear(ModuleDefinition module, ModReferences refs)
        {
            var subF = refs.Get("WearSites", "SubF");
            var subI = refs.Get("CheatNoWearAndDrain", "SubI");
            var addF = refs.Get("CheatNoWearAndDrain", "AddF");
            var found = new List<KeyValuePair<Instruction, NoWearSite>>();
            foreach (var site in All.Concat(Added))
            {
                var method = module.LookupToken(new MetadataToken(TokenType.Method, (uint)site.MethodRid)) as MethodDefinition;
                var ins = method?.Body.Instructions.SingleOrDefault(i => i.Offset == site.ILOffset);
                if (ins == null || ins.OpCode.Value != site.OpCode || !(ins.Next?.Operand is FieldReference))
                {
                    throw new PatchException($"No Wear: unexpected code at method {site.MethodRid} IL {site.ILOffset}.");
                }
                found.Add(new KeyValuePair<Instruction, NoWearSite>(ins, site));
            }
            foreach (var e in found)
            {
                var ins = e.Key;
                bool isFloat = ((FieldReference)ins.Next.Operand).FieldType.MetadataType == MetadataType.Single;
                bool add = ins.OpCode == OpCodes.Add;
                if (add && !isFloat) { throw new PatchException("No Wear: int add site."); }
                var call = add ? addF : isFloat ? subF : subI;
                var method = (MethodDefinition)module.LookupToken(new MetadataToken(TokenType.Method, (uint)e.Value.MethodRid));
                ins.OpCode = OpCodes.Ldc_I4;
                ins.Operand = (int)e.Value.Category;
                method.Body.GetILProcessor().InsertAfter(ins, Instruction.Create(OpCodes.Call, call));
            }
            return found.Count;
        }

        public static readonly NoWearSite[] All =
        {
            new NoWearSite(57737, 301, 161, 0x59, NoWearCategory.Parts), // condition: CarCollisions::ApplyDamage
            new NoWearSite(57966, 301, 390, 0x59, NoWearCategory.Parts), // condition: CarCollisions::ApplyDamage
            new NoWearSite(58195, 301, 619, 0x59, NoWearCategory.Parts), // condition: CarCollisions::ApplyDamage
            new NoWearSite(58424, 301, 848, 0x59, NoWearCategory.Parts), // condition: CarCollisions::ApplyDamage
            new NoWearSite(58647, 301, 1071, 0x59, NoWearCategory.Parts), // condition: CarCollisions::ApplyDamage
            new NoWearSite(58870, 301, 1294, 0x59, NoWearCategory.Parts), // condition: CarCollisions::ApplyDamage
            new NoWearSite(59068, 301, 1492, 0x59, NoWearCategory.Parts), // condition: CarCollisions::ApplyDamage
            new NoWearSite(59513, 305, 293, 0x59, NoWearCategory.Battery), // charge: CarHorn::Update
            new NoWearSite(75523, 357, 1199, 0x59, NoWearCategory.Battery), // charge: CarLogic::Update
            new NoWearSite(75813, 357, 1489, 0x59, NoWearCategory.Battery), // charge: CarLogic::Update
            new NoWearSite(76126, 357, 1802, 0x59, NoWearCategory.Battery), // charge: CarLogic::Update
            new NoWearSite(76416, 357, 2092, 0x59, NoWearCategory.Battery), // charge: CarLogic::Update
            new NoWearSite(135390, 439, 58, 0x59, NoWearCategory.Water), // currentWaterCharges: CarPerformance::Minus1Water
            new NoWearSite(140564, 455, 124, 0x59, NoWearCategory.Tyres), // condition: CarPerformance::PotHoleHitFLWheel
            new NoWearSite(140780, 456, 124, 0x59, NoWearCategory.Tyres), // condition: CarPerformance::PotHoleHitFRWheel
            new NoWearSite(140996, 457, 124, 0x59, NoWearCategory.Tyres), // condition: CarPerformance::PotHoleHitRLWheel
            new NoWearSite(141212, 458, 124, 0x59, NoWearCategory.Tyres), // condition: CarPerformance::PotHoleHitRRWheel
            new NoWearSite(307057, 686, 125, 0x59, NoWearCategory.Water), // currentWaterCharges: EngineComponent::LeakWater
            new NoWearSite(310423, 693, 95, 0x59, NoWearCategory.FuelAndOil), // currentFuelAmount: EngineComponent::LeakFuel
            new NoWearSite(310555, 694, 111, 0x59, NoWearCategory.Parts), // condition: EngineComponent::CarburettorDurabilityLossCalc
            new NoWearSite(311307, 695, 111, 0x59, NoWearCategory.Parts), // condition: EngineComponent::AirFilterDurabilityLossCalc
            new NoWearSite(312085, 696, 137, 0x59, NoWearCategory.Parts), // condition: EngineComponent::EngineDurabilityLossCalc
            new NoWearSite(314058, 698, 1026, 0x59, NoWearCategory.Tyres), // condition: EngineComponent::TyreDurabilityLossCalc
            new NoWearSite(314124, 698, 1092, 0x59, NoWearCategory.Tyres), // condition: EngineComponent::TyreDurabilityLossCalc
            new NoWearSite(314145, 698, 1113, 0x59, NoWearCategory.Tyres), // condition: EngineComponent::TyreDurabilityLossCalc
            new NoWearSite(314997, 698, 1965, 0x59, NoWearCategory.Tyres), // condition: EngineComponent::TyreDurabilityLossCalc
            new NoWearSite(315063, 698, 2031, 0x59, NoWearCategory.Tyres), // condition: EngineComponent::TyreDurabilityLossCalc
            new NoWearSite(315084, 698, 2052, 0x59, NoWearCategory.Tyres), // condition: EngineComponent::TyreDurabilityLossCalc
            new NoWearSite(315930, 698, 2898, 0x59, NoWearCategory.Tyres), // condition: EngineComponent::TyreDurabilityLossCalc
            new NoWearSite(315989, 698, 2957, 0x59, NoWearCategory.Tyres), // condition: EngineComponent::TyreDurabilityLossCalc
            new NoWearSite(316019, 698, 2987, 0x59, NoWearCategory.Tyres), // condition: EngineComponent::TyreDurabilityLossCalc
            new NoWearSite(316527, 698, 3495, 0x59, NoWearCategory.Tyres), // condition: EngineComponent::TyreDurabilityLossCalc
            new NoWearSite(316585, 698, 3553, 0x59, NoWearCategory.Tyres), // condition: EngineComponent::TyreDurabilityLossCalc
            new NoWearSite(316615, 698, 3583, 0x59, NoWearCategory.Tyres), // condition: EngineComponent::TyreDurabilityLossCalc
            new NoWearSite(316703, 698, 3671, 0x59, NoWearCategory.Tyres), // condition: EngineComponent::TyreDurabilityLossCalc
            new NoWearSite(316773, 698, 3741, 0x59, NoWearCategory.Tyres), // condition: EngineComponent::TyreDurabilityLossCalc
            new NoWearSite(316831, 698, 3799, 0x59, NoWearCategory.Tyres), // condition: EngineComponent::TyreDurabilityLossCalc
            new NoWearSite(316915, 698, 3883, 0x59, NoWearCategory.Tyres), // condition: EngineComponent::TyreDurabilityLossCalc
            new NoWearSite(318275, 698, 5243, 0x59, NoWearCategory.Tyres), // condition: EngineComponent::TyreDurabilityLossCalc
            new NoWearSite(1412470, 3112, 2154, 0x59, NoWearCategory.Battery), // charge: IgnitionLogic::Update
            new NoWearSite(1413009, 3112, 2693, 0x59, NoWearCategory.Battery), // charge: IgnitionLogic::Update
            new NoWearSite(1413465, 3112, 3149, 0x59, NoWearCategory.Battery), // charge: IgnitionLogic::Update
            new NoWearSite(1413922, 3112, 3606, 0x59, NoWearCategory.Battery), // charge: IgnitionLogic::Update
            new NoWearSite(1414235, 3112, 3919, 0x59, NoWearCategory.Battery), // charge: IgnitionLogic::Update
            new NoWearSite(1416319, 3127, 239, 0x59, NoWearCategory.FuelAndOil), // currentFuelAmount: $::MoveNext
            new NoWearSite(1686059, 4593, 663, 0x59, NoWearCategory.FuelAndOil), // currentFuelAmount: CarControleScript::Update
            new NoWearSite(1686880, 4597, 452, 0x59, NoWearCategory.FuelAndOil), // currentFuelAmount: CarControleScript::CalculateSpeed
            new NoWearSite(1687094, 4597, 666, 0x58, NoWearCategory.FuelAndOil), // currentFuelAmount: CarControleScript::CalculateSpeed
            new NoWearSite(1702440, 4638, 1848, 0x59, NoWearCategory.Tyres), // condition: SkiddingScript::Update
            new NoWearSite(1702616, 4638, 2024, 0x59, NoWearCategory.Tyres), // condition: SkiddingScript::Update
            new NoWearSite(1702792, 4638, 2200, 0x59, NoWearCategory.Tyres), // condition: SkiddingScript::Update
            new NoWearSite(1702967, 4638, 2375, 0x59, NoWearCategory.Tyres), // condition: SkiddingScript::Update
            new NoWearSite(1703143, 4638, 2551, 0x59, NoWearCategory.Tyres), // condition: SkiddingScript::Update
            new NoWearSite(1703319, 4638, 2727, 0x59, NoWearCategory.Tyres), // condition: SkiddingScript::Update
            new NoWearSite(1704044, 4638, 3452, 0x59, NoWearCategory.Tyres), // condition: SkiddingScript::Update
            new NoWearSite(1704220, 4638, 3628, 0x59, NoWearCategory.Tyres), // condition: SkiddingScript::Update
            new NoWearSite(1704396, 4638, 3804, 0x59, NoWearCategory.Tyres), // condition: SkiddingScript::Update
            new NoWearSite(1704571, 4638, 3979, 0x59, NoWearCategory.Tyres), // condition: SkiddingScript::Update
            new NoWearSite(1704747, 4638, 4155, 0x59, NoWearCategory.Tyres), // condition: SkiddingScript::Update
            new NoWearSite(1704923, 4638, 4331, 0x59, NoWearCategory.Tyres), // condition: SkiddingScript::Update
            new NoWearSite(1705957, 4638, 5365, 0x59, NoWearCategory.Tyres), // condition: SkiddingScript::Update
            new NoWearSite(1706133, 4638, 5541, 0x59, NoWearCategory.Tyres), // condition: SkiddingScript::Update
            new NoWearSite(1706309, 4638, 5717, 0x59, NoWearCategory.Tyres), // condition: SkiddingScript::Update
            new NoWearSite(1706484, 4638, 5892, 0x59, NoWearCategory.Tyres), // condition: SkiddingScript::Update
            new NoWearSite(1706660, 4638, 6068, 0x59, NoWearCategory.Tyres), // condition: SkiddingScript::Update
            new NoWearSite(1706836, 4638, 6244, 0x59, NoWearCategory.Tyres), // condition: SkiddingScript::Update
            new NoWearSite(1707561, 4638, 6969, 0x59, NoWearCategory.Tyres), // condition: SkiddingScript::Update
            new NoWearSite(1707737, 4638, 7145, 0x59, NoWearCategory.Tyres), // condition: SkiddingScript::Update
            new NoWearSite(1707913, 4638, 7321, 0x59, NoWearCategory.Tyres), // condition: SkiddingScript::Update
            new NoWearSite(1708088, 4638, 7496, 0x59, NoWearCategory.Tyres), // condition: SkiddingScript::Update
            new NoWearSite(1708264, 4638, 7672, 0x59, NoWearCategory.Tyres), // condition: SkiddingScript::Update
            new NoWearSite(1708440, 4638, 7848, 0x59, NoWearCategory.Tyres), // condition: SkiddingScript::Update
            new NoWearSite(1288337, 2587, 2765, 0x59, NoWearCategory.FuelAndOil), // fuelMix: RefuelLogic::Update
            new NoWearSite(1288099, 2587, 2527, 0x59, NoWearCategory.FuelAndOil), // fuelTillOilDown: RefuelLogic::Update
            new NoWearSite(427745, 1146, 385, 0x59, NoWearCategory.FuelAndOil), // fuelMix: FuelSupplyRelay::PortableFuelActionNoOil
            new NoWearSite(427587, 1146, 227, 0x59, NoWearCategory.FuelAndOil), // fuelTillOilDown: FuelSupplyRelay::PortableFuelActionNoOil
            new NoWearSite(428501, 1147, 385, 0x59, NoWearCategory.FuelAndOil), // fuelMix: FuelSupplyRelay::PortableFuelActionLeanOil
            new NoWearSite(428343, 1147, 227, 0x59, NoWearCategory.FuelAndOil), // fuelTillOilDown: FuelSupplyRelay::PortableFuelActionLeanOil
            new NoWearSite(429781, 1148, 385, 0x59, NoWearCategory.FuelAndOil), // fuelMix: FuelSupplyRelay::PortableFuelActionOptimalOil
            new NoWearSite(429623, 1148, 227, 0x59, NoWearCategory.FuelAndOil), // fuelTillOilDown: FuelSupplyRelay::PortableFuelActionOptimalOil
        };

        // Wear the 1.2.1 table missed. Not part of the 1.1 byte patch, so they have no file offset
        // (-1) and stay out of All.
        // - The durability calculations of carburettor, air filter, and engine
        //   block also wear the part while reversing (negative speed rate, "condition + rate * deltaTime").
        // - A collision also lowers the car's total condition directly; the window
        //   cracks (CarLogic.CarDamageUp) show 1 - carCondition / carDurability, so without this site
        //   a crash cracked the windows although no part lost condition.
        public static readonly NoWearSite[] Added =
        {
            new NoWearSite(-1, 300, 361, 0x59, NoWearCategory.Parts), // carCondition: CarCollisions::OnCollisionEnter
            new NoWearSite(-1, 694, 144, 0x58, NoWearCategory.Parts), // condition: EngineComponent::CarburettorDurabilityLossCalc
            new NoWearSite(-1, 695, 144, 0x58, NoWearCategory.Parts), // condition: EngineComponent::AirFilterDurabilityLossCalc
            new NoWearSite(-1, 696, 170, 0x58, NoWearCategory.Parts), // condition: EngineComponent::EngineDurabilityLossCalc
        };
    }
}
