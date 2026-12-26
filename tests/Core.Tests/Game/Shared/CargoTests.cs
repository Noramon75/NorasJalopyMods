using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace NorasJalopyMods.Core.Tests
{
    // Goods lie in places of many sizes (InventoryLogic); code that knows only the single places
    // misses the large goods. These tests keep Cargo complete and the only way to them.
    public class CargoTests
    {
        const string Inventory = "InventoryLogic";

        // The types that read the places themselves, and why single or free places are meant.
        static readonly string[] Exceptions =
        {
            "FixInventorySlots",  // lets the game count its single places again
            "QolBasketCollects",  // looks for a free place of the item's size
            "QolStorageFromBack", // the order of the single places
        };

        [Fact]
        public void Places_reads_every_place_of_the_game_s_inventory()
        {
            using var game = AssemblyDefinition.ReadAssembly(new MemoryStream(TestData.RequireOriginal()));
            using var mod = AssemblyDefinition.ReadAssembly(TestData.ModAssembly);
            var places = mod.MainModule.GetType("NorasJalopyMods.Cargo").Methods.Single(m => m.Name == "Places");
            Assert.Equal(PlaceFields(game), PlaceReads(places).Distinct().OrderBy(n => n, StringComparer.Ordinal));
        }

        [Fact]
        public void Only_Cargo_and_the_named_exceptions_read_the_places()
        {
            var fields = PlaceFields(TestData.RequireOriginal());
            using var mod = AssemblyDefinition.ReadAssembly(TestData.ModAssembly);
            var readers = Methods(mod).Where(m => PlaceReads(m).Any(fields.Contains) || ListsInventoryFields(m)).Select(Owner).Distinct();
            Assert.Equal(Exceptions.Append("Cargo").OrderBy(n => n, StringComparer.Ordinal), readers.OrderBy(n => n, StringComparer.Ordinal));
        }

        static List<string> PlaceFields(byte[] game)
        {
            using var asm = AssemblyDefinition.ReadAssembly(new MemoryStream(game));
            return PlaceFields(asm);
        }

        // Every array of places, whatever its name, and the wheel holders.
        static List<string> PlaceFields(AssemblyDefinition game)
        {
            var fields = game.MainModule.GetType(Inventory).Fields
                .Where(f => f.FieldType.FullName is "UnityEngine.GameObject[]" or "UnityEngine.Transform[]"
                    || (f.FieldType.FullName == "UnityEngine.GameObject" && f.Name.StartsWith("wheelHolder", StringComparison.Ordinal)))
                .Select(f => f.Name).OrderBy(n => n, StringComparer.Ordinal).ToList();
            Assert.Equal(16, fields.Count);
            return fields;
        }

        static IEnumerable<string> PlaceReads(MethodDefinition method) =>
            method.Body.Instructions.Where(i => i.OpCode.Code is Code.Ldfld or Code.Ldflda)
                .Select(i => (FieldReference)i.Operand).Where(f => f.DeclaringType.Name == Inventory).Select(f => f.Name);

        // Reflection over the inventory's fields would pass by the check of the field reads.
        static bool ListsInventoryFields(MethodDefinition method) =>
            method.Body.Instructions.Any(i => i.OpCode.Code == Code.Ldtoken && i.Operand is TypeReference { Name: Inventory })
            && method.Body.Instructions.Any(i => i.Operand is MethodReference { Name: "GetFields" });

        static IEnumerable<MethodDefinition> Methods(AssemblyDefinition asm) =>
            asm.MainModule.GetTypes().SelectMany(t => t.Methods).Where(m => m.HasBody);

        // The outermost type, so iterators and lambdas count for the class they are written in.
        static string Owner(MethodDefinition method)
        {
            TypeDefinition type = method.DeclaringType;
            while (type.DeclaringType != null) { type = type.DeclaringType; }
            return type.Name;
        }
    }
}
