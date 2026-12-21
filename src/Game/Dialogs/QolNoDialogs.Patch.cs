using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static NorasJalopyMods.Core.GamePatcher;

namespace NorasJalopyMods.Core
{
    // App side of QolNoDialogs: patch sites (game side: Dialogs/QolNoDialogs.cs).
    internal static class QolNoDialogsPatch
    {
        // The speakers and their kind (QolNoDialogs): the uncle speaks in the tutorial's code too.
        static readonly Dictionary<string, int> Speakers = new Dictionary<string, int>
        {
            ["UncleLogic"] = 1, ["Scene1_Logic"] = 1, ["MotelLogic"] = 2, ["doorKnocking"] = 3, ["BorderLogic"] = 4, ["Shop"] = 5, ["LaikaBuilding"] = 6,
        };

        // The speakers whose voice is an AudioSource.Play() right after the line starts.
        static readonly string[] Voices = { "MotelLogic", "BorderLogic", "Shop", "LaikaBuilding" };

        // Expected number of sites per count key in game 1.0.
        internal static readonly Dictionary<string, int> Counts = new Dictionary<string, int>
        {
            ["NoDialogs.Bubble"] = 107,
            ["NoDialogs.UncleVoice"] = 1,
            ["NoDialogs.Voice"] = 4,
            ["NoDialogs.BorderHints"] = 10,
            ["NoDialogs.ShopHints"] = 6,
            ["NoDialogs.FineTogether"] = 1,
        };

        // The lines a hint replaces: the guard's greeting that asks for the papers (greet_01), his fine lines (15, 24, 33), and "choose a route" (19),
        // the shopkeeper's "not enough money" (01 to 03) and "we do not buy that" (nonesell 01 to 03).
        static readonly string[] BorderKeys = { "ba_gen_greet_01", "ba_gen_journ_15", "ba_gen_journ_19", "ba_gen_journ_24", "ba_gen_journ_33" };
        static readonly string[] ShopKeys = { "sk_shp_nomny_01", "sk_shp_nomny_02", "sk_shp_nomny_03", "sk_nonesell_01", "sk_nonesell_02", "sk_nonesell_03" };

        internal static void Patch(ModuleDefinition module, ModReferences refs, Dictionary<string, int> counts)
        {
            // After every Director.BubbleOn / YellBubbleOn: QolNoDialogs.Bubble(kind).
            var bubble = refs.Get("QolNoDialogs", "Bubble");
            int bubbles = 0;
            foreach (var type in module.Types.Where(t => Speakers.ContainsKey(t.Name)))
            {
                int kind = Speakers[type.Name];
                foreach (var method in AndNested(type).SelectMany(t => t.Methods).Where(m => m.HasBody))
                {
                    var il = method.Body.GetILProcessor();
                    foreach (var ins in method.Body.Instructions.ToList())
                    {
                        if (!(ins.OpCode == OpCodes.Callvirt || ins.OpCode == OpCodes.Call) || !(ins.Operand is MethodReference m)) { continue; }
                        if (m.DeclaringType.Name != "Director" || (m.Name != "BubbleOn" && m.Name != "YellBubbleOn")) { continue; }
                        var call = il.Create(OpCodes.Call, bubble);
                        il.InsertAfter(ins, call);
                        il.InsertAfter(ins, il.Create(OpCodes.Ldc_I4, kind));
                        bubbles++;
                    }
                }
            }
            counts["NoDialogs.Bubble"] = bubbles;

            // The uncle's voice: "if (QolNoDialogs.MuteUncle(this)) return;" in UncleLogic.AudioSpeech.
            counts["NoDialogs.UncleVoice"] = SkipPrefix(module, "UncleLogic", "AudioSpeech", refs.Get("QolNoDialogs", "MuteUncle"));

            // The other voices: the first AudioSource.Play() after each StartTypeText goes through
            // QolNoDialogs.Voice.
            var voice = refs.Get("QolNoDialogs", "Voice");
            int voices = 0;
            foreach (var type in module.Types.Where(t => Voices.Contains(t.Name)))
            {
                foreach (var method in AndNested(type).SelectMany(t => t.Methods).Where(m => m.HasBody))
                {
                    bool afterLine = false;
                    foreach (var ins in method.Body.Instructions)
                    {
                        if (!(ins.Operand is MethodReference m)) { continue; }
                        if (m.Name == "StartTypeText") { afterLine = true; continue; }
                        if (afterLine && ins.OpCode == OpCodes.Callvirt && m.Name == "Play" && m.DeclaringType.Name == "AudioSource" && !m.HasParameters)
                        {
                            ins.OpCode = OpCodes.Call;
                            ins.Operand = voice;
                            voices++;
                            afterLine = false;
                        }
                    }
                }
            }
            counts["NoDialogs.Voice"] = voices;

            // Language.Get(key, "Speech") of these lines (ldstr key; ldstr "Speech"; call Get) goes
            // through QolNoDialogs.BorderLine / ShopLine, same arguments and result.
            counts["NoDialogs.BorderHints"] = SwapLines(module, "BorderLogic", BorderKeys, refs.Get("QolNoDialogs", "BorderLine"));
            counts["NoDialogs.ShopHints"] = SwapLines(module, "Shop", ShopKeys, refs.Get("QolNoDialogs", "ShopLine"));
            // Prefix QolNoDialogs.BeforeFinePaid(this) in BorderLogic.FinePaid: the goods fine and an
            // owed driving fine as one payment while the guard's lines are hidden.
            counts["NoDialogs.FineTogether"] = Prefix(module, "BorderLogic", "FinePaid", refs.Get("QolNoDialogs", "BeforeFinePaid"));
        }

        static int SwapLines(ModuleDefinition module, string typeName, string[] keys, MethodReference hook)
        {
            int n = 0;
            foreach (var type in module.Types.Where(t => t.Name == typeName))
            {
                foreach (var method in AndNested(type).SelectMany(t => t.Methods).Where(m => m.HasBody))
                {
                    foreach (var ins in method.Body.Instructions)
                    {
                        if (ins.OpCode != OpCodes.Call || !(ins.Operand is MethodReference m) || m.Name != "Get" || m.DeclaringType.Name != "Language") { continue; }
                        var sheet = ins.Previous;
                        var key = sheet == null ? null : sheet.Previous;
                        if (sheet == null || sheet.OpCode != OpCodes.Ldstr || (string)sheet.Operand != "Speech") { continue; }
                        if (key == null || key.OpCode != OpCodes.Ldstr || !keys.Contains((string)key.Operand)) { continue; }
                        ins.Operand = hook;
                        n++;
                    }
                }
            }
            return n;
        }

        static IEnumerable<TypeDefinition> AndNested(TypeDefinition type) => new[] { type }.Concat(type.NestedTypes.SelectMany(AndNested));
    }
}
