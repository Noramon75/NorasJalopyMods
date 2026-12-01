using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of EcoMoneyCents: patch sites (game side: Economy/EcoMoneyCents.cs).
    internal static class EcoMoneyCentsPatch
    {
        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["MoneyCentsCharge"] = 2,
            ["MoneyCentsFunds"] = 11,
            ["MoneyCentsShow"] = 1,
            ["MoneyCentsSave"] = 1,
            ["MoneyCentsLoad"] = 1,
        };

        // The classes whose purchases the mod follows: the shop and the Laika catalogue page, with the
        // compiler-generated types of their coroutines.
        static readonly string[] Types = { "Shop", "EngineComponentsCataloguePage" };

        static IEnumerable<MethodDefinition> Methods(TypeDefinition type)
        {
            foreach (var m in type.Methods.Where(m => m.HasBody)) { yield return m; }
            foreach (var n in type.NestedTypes) { foreach (var m in Methods(n)) { yield return m; } }
        }

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            var charge = refs.Get("EcoMoneyCents", "Charge");
            var funds = refs.Get("EcoMoneyCents", "Funds");
            int chargeSites = 0, fundsSites = 0;
            foreach (string name in Types)
            {
                var type = module.GetType(name) ?? throw new PatchException($"Type {name} not found.");
                foreach (var method in Methods(type))
                {
                    foreach (var ins in method.Body.Instructions)
                    {
                        // "(int)((float)incomingFunds - price)": the sub (stack: both floats) becomes
                        // Charge, which returns a float, and the game's conv.i4 follows.
                        if (ins.OpCode == OpCodes.Sub && ins.Next != null && ins.Next.OpCode == OpCodes.Conv_I4
                            && ins.Next.Next != null && IsField(ins.Next.Next, OpCodes.Stfld, "Wallet", "incomingFunds"))
                        {
                            ins.OpCode = OpCodes.Call;
                            ins.Operand = charge;
                            chargeSites++;
                        }
                        // "(float)wallet.totalWealth" in the affordability checks: the conv.r4 becomes Funds(int).
                        else if (ins.OpCode == OpCodes.Conv_R4 && ins.Previous != null && IsField(ins.Previous, OpCodes.Ldfld, "Wallet", "totalWealth"))
                        {
                            ins.OpCode = OpCodes.Call;
                            ins.Operand = funds;
                            fundsSites++;
                        }
                    }
                }
            }
            counts["MoneyCentsCharge"] = chargeSites;
            counts["MoneyCentsFunds"] = fundsSites;

            // The end of Wallet.ChangeMoneyPart2 calls ReturnMoney; Show sets the text first and calls it.
            counts["MoneyCentsShow"] = ReplaceCall(FindMethod(module, "Wallet", "ChangeMoneyPart2"), "Wallet", "ReturnMoney", refs.Get("EcoMoneyCents", "Show"));

            // mainMenu.SaveData: ES2.Save<int>(totalWealth, "moneyAmount") also saves the cents.
            var saveWhole = refs.Get("EcoMoneyCents", "SaveWhole");
            int saves = 0;
            foreach (var ins in FindMethodByName(module, "mainMenu", "SaveData").Body.Instructions)
            {
                if (ins.OpCode == OpCodes.Call && ins.Operand is GenericInstanceMethod g && g.DeclaringType.Name == "ES2" && g.Name == "Save"
                    && ins.Previous != null && ins.Previous.OpCode == OpCodes.Ldstr && (string)ins.Previous.Operand == "moneyAmount")
                {
                    ins.Operand = saveWhole;
                    saves++;
                }
            }
            counts["MoneyCentsSave"] = saves;

            // mainMenu.LoadPlayerDetails ends in Wallet.UpdateWealth after loading totalWealth.
            counts["MoneyCentsLoad"] = ReplaceCall(FindMethod(module, "mainMenu", "LoadPlayerDetails"), "Wallet", "UpdateWealth", refs.Get("EcoMoneyCents", "LoadAndUpdate"));
        }
    }
}
