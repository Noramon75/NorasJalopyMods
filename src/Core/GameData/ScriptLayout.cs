using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mono.Cecil;

namespace NorasJalopyMods.Core
{
    // The serialized fields of the game's MonoBehaviour scripts, taken from Assembly-UnityScript.dll:
    // a player build has no type tree for them, so the order and kind of the fields come from the
    // class definitions. Unity serializes the public and [SerializeField] instance fields of the
    // class and its base classes (base first) that it can store: numbers, booleans, strings,
    // vectors and colours, references to Unity objects, enums, arrays and lists of these, and
    // [Serializable] classes. The patcher adds no fields, so the patched DLL gives the same layout.
    public sealed class ScriptLayout
    {
        public enum Kind { Int, Float, Bool, Byte, Short, Long, Double, String, Ptr, Vector2, Vector3, Vector4, Bounds, Class, Unsupported }

        public sealed class Field
        {
            public string Name { get; set; }
            public Kind Kind { get; set; }
            public bool IsList { get; set; }
            public string ClassName { get; set; }  // Kind.Class: the [Serializable] class
            public string TypeName { get; set; }   // Kind.Unsupported: the field type, for the error
        }

        readonly Dictionary<string, IList<Field>> layouts;

        ScriptLayout(Dictionary<string, IList<Field>> layouts) { this.layouts = layouts; }

        public IList<Field> Fields(string type)
        {
            if (!layouts.TryGetValue(type, out IList<Field> fields)) { throw new InvalidDataException("no layout for the script " + type); }
            return fields;
        }

        // The layouts of the given scripts (and of the [Serializable] classes they use) from the game
        // DLL; UnityEngine.dll next to it resolves the engine types.
        public static ScriptLayout Load(string gameDll, params string[] types)
        {
            var resolver = new DefaultAssemblyResolver();
            resolver.AddSearchDirectory(Path.GetDirectoryName(Path.GetFullPath(gameDll)));
            using (var assembly = AssemblyDefinition.ReadAssembly(gameDll, new ReaderParameters { AssemblyResolver = resolver }))
            {
                ModuleDefinition module = assembly.MainModule;
                var byName = module.Types.ToDictionary(t => t.FullName, StringComparer.Ordinal);
                var layouts = new Dictionary<string, IList<Field>>(StringComparer.Ordinal);
                var queue = new Queue<string>(types);
                while (queue.Count > 0)
                {
                    string name = queue.Dequeue();
                    if (layouts.ContainsKey(name)) { continue; }
                    if (!byName.TryGetValue(name, out TypeDefinition type)) { throw new InvalidDataException("the game DLL has no class " + name); }
                    IList<Field> fields = FieldsOf(module, byName, type);
                    layouts[name] = fields;
                    foreach (Field f in fields.Where(f => f.Kind == Kind.Class)) { queue.Enqueue(f.ClassName); }
                }
                resolver.Dispose();
                return new ScriptLayout(layouts);
            }
        }

        static IList<Field> FieldsOf(ModuleDefinition module, Dictionary<string, TypeDefinition> byName, TypeDefinition type)
        {
            var chain = new List<TypeDefinition>();
            for (TypeDefinition t = type; t != null && t.Namespace != "UnityEngine" && t.FullName != "System.Object";)
            {
                chain.Insert(0, t);
                t = t.BaseType != null && t.BaseType.Scope == module && byName.TryGetValue(t.BaseType.FullName, out TypeDefinition b) ? b : null;
            }
            var fields = new List<Field>();
            foreach (TypeDefinition t in chain)
            {
                foreach (FieldDefinition f in t.Fields)
                {
                    if (f.IsStatic || f.IsInitOnly || f.IsLiteral || f.IsNotSerialized) { continue; }
                    if (!f.IsPublic && !f.CustomAttributes.Any(a => a.AttributeType.Name == "SerializeField")) { continue; }
                    Field field = Describe(module, f.FieldType, false);
                    if (field == null) { continue; }
                    field.Name = f.Name;
                    fields.Add(field);
                }
            }
            return fields;
        }

        // Null for a field Unity does not serialize (nested lists, dictionaries, other classes).
        static Field Describe(ModuleDefinition module, TypeReference type, bool inList)
        {
            if (type is ArrayType array)
            {
                if (array.Rank != 1 || inList) { return null; }
                return AsList(Describe(module, array.ElementType, true));
            }
            if (type is GenericInstanceType generic && generic.ElementType.FullName == "System.Collections.Generic.List`1")
            {
                if (inList) { return null; }
                return AsList(Describe(module, generic.GenericArguments[0], true));
            }
            switch (type.FullName)
            {
                case "System.Int32": case "System.UInt32": case "UnityEngine.Color32": case "UnityEngine.LayerMask": return new Field { Kind = Kind.Int };
                case "System.Single": return new Field { Kind = Kind.Float };
                case "System.Boolean": return new Field { Kind = Kind.Bool };
                case "System.Byte": case "System.SByte": return new Field { Kind = Kind.Byte };
                case "System.Int16": case "System.UInt16": case "System.Char": return new Field { Kind = Kind.Short };
                case "System.Int64": case "System.UInt64": return new Field { Kind = Kind.Long };
                case "System.Double": return new Field { Kind = Kind.Double };
                case "System.String": return new Field { Kind = Kind.String };
                case "UnityEngine.Vector2": return new Field { Kind = Kind.Vector2 };
                case "UnityEngine.Vector3": return new Field { Kind = Kind.Vector3 };
                case "UnityEngine.Vector4": case "UnityEngine.Quaternion": case "UnityEngine.Color": case "UnityEngine.Rect": return new Field { Kind = Kind.Vector4 };
                case "UnityEngine.Bounds": return new Field { Kind = Kind.Bounds };
            }
            TypeDefinition def = Resolve(type);
            if (def == null) { return new Field { Kind = Kind.Unsupported, TypeName = type.FullName }; }
            if (def.IsEnum) { return new Field { Kind = Kind.Int }; }
            for (TypeDefinition b = def; b != null; b = b.BaseType == null ? null : Resolve(b.BaseType))
            {
                if (b.FullName == "UnityEngine.Object") { return new Field { Kind = Kind.Ptr }; }
            }
            if (def.Module == module && (def.Attributes & TypeAttributes.Serializable) != 0) { return new Field { Kind = Kind.Class, ClassName = def.FullName }; }
            if (def.Namespace == "UnityEngine" && (def.Attributes & TypeAttributes.Serializable) != 0) { return new Field { Kind = Kind.Unsupported, TypeName = def.FullName }; }
            return null;
        }

        static Field AsList(Field element)
        {
            if (element == null) { return null; }
            element.IsList = true;
            return element;
        }

        static TypeDefinition Resolve(TypeReference type)
        {
            try { return type.Resolve(); }
            catch (AssemblyResolutionException) { return null; }
        }

        // The fields of one script read from a MonoBehaviour's data after the MonoBehaviour's own
        // fields (game object, enabled, script, name). Values: int, float, bool, string, UnityPtr,
        // or a list of these; other kinds are read and dropped. Throws InvalidDataException when the
        // data does not match the layout, including bytes left over at the end.
        public IDictionary<string, object> Read(byte[] monoBehaviour, string type)
        {
            var r = new UnityReader(monoBehaviour);
            try
            {
                r.Ptr();     // m_GameObject
                r.Bool();    // m_Enabled
                r.Ptr();     // m_Script
                r.String();  // m_Name
                IDictionary<string, object> values = ReadClass(r, type);
                if (r.Position != r.Length) { throw new InvalidDataException("the data of " + type + " does not match its layout (" + (r.Length - r.Position) + " bytes left)"); }
                return values;
            }
            catch (ArgumentOutOfRangeException) { throw new InvalidDataException("the data of " + type + " is shorter than its layout"); }
        }

        IDictionary<string, object> ReadClass(UnityReader r, string type)
        {
            var values = new Dictionary<string, object>(StringComparer.Ordinal);
            foreach (Field f in Fields(type))
            {
                if (f.IsList)
                {
                    int n = r.Int32();
                    if (n < 0 || n > r.Length) { throw new InvalidDataException("the data of " + type + " does not match its layout (field " + f.Name + ")"); }
                    var list = new List<object>(n);
                    for (int i = 0; i < n; i++) { list.Add(ReadValue(r, f, type)); }
                    if (f.Kind == Kind.Bool || f.Kind == Kind.Byte || f.Kind == Kind.Short) { r.Align(); }
                    values[f.Name] = list;
                }
                else { values[f.Name] = ReadValue(r, f, type); }
            }
            return values;
        }

        object ReadValue(UnityReader r, Field f, string type)
        {
            switch (f.Kind)
            {
                case Kind.Int: return r.Int32();
                case Kind.Float: return r.Single();
                case Kind.Bool: return f.IsList ? r.Byte() != 0 : r.Bool();
                case Kind.Byte:
                {
                    byte b = r.Byte();
                    if (!f.IsList) { r.Align(); }
                    return (int)b;
                }
                case Kind.Short:
                {
                    int v = r.UInt16();
                    if (!f.IsList) { r.Align(); }
                    return v;
                }
                case Kind.Long: return r.Int64();
                case Kind.Double: r.Skip(8); return null;
                case Kind.String: return r.String();
                case Kind.Ptr: return r.Ptr();
                case Kind.Vector2: r.Skip(8); return null;
                case Kind.Vector3: r.Skip(12); return null;
                case Kind.Vector4: r.Skip(16); return null;
                case Kind.Bounds: r.Skip(24); return null;
                case Kind.Class: return ReadClass(r, f.ClassName);
                default: throw new InvalidDataException("the field " + type + "." + f.Name + " has a type the reader does not know (" + f.TypeName + ")");
            }
        }
    }
}
