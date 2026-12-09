namespace NorasJalopyMods.Core
{
    // Easy Save 2 identifies a record's value type by a hash of the .NET type name (ES2Type.GetHash
    // in the game's ES2.dll, a Paul Hsieh style hash of Type.ToString()). Ported unchanged.
    public static class Es2Hash
    {
        public static readonly int Boolean = Of("System.Boolean");
        public static readonly int Int32 = Of("System.Int32");
        public static readonly int Single = Of("System.Single");
        public static readonly int String = Of("System.String");
        public static readonly int Color = Of("UnityEngine.Color");

        public static int Of(string typeName)
        {
            if (string.IsNullOrEmpty(typeName)) { return 0; }
            unchecked
            {
                int length = typeName.Length;
                uint hash = (uint)length;
                int odd = length & 1;
                length >>= 1;
                int i = 0;
                while (length > 0)
                {
                    hash += typeName[i];
                    uint tmp = ((uint)typeName[i + 1] << 11) ^ hash;
                    hash = (hash << 16) ^ tmp;
                    i += 2;
                    hash += hash >> 11;
                    length--;
                }
                if (odd == 1)
                {
                    hash += typeName[i];
                    hash ^= hash << 11;
                    hash += hash >> 17;
                }
                hash ^= hash << 3;
                hash += hash >> 5;
                hash ^= hash << 4;
                hash += hash >> 17;
                hash ^= hash << 25;
                return (int)(hash + (hash >> 6));
            }
        }

        public static int Of(Es2ValueType type)
        {
            switch (type)
            {
                case Es2ValueType.Boolean: return Boolean;
                case Es2ValueType.Int32: return Int32;
                case Es2ValueType.Single: return Single;
                case Es2ValueType.String: return String;
                case Es2ValueType.Color: return Color;
                default: throw new System.ArgumentException("No hash for " + type + ".", nameof(type));
            }
        }

        public static Es2ValueType TypeOf(int hash)
        {
            if (hash == Boolean) { return Es2ValueType.Boolean; }
            if (hash == Int32) { return Es2ValueType.Int32; }
            if (hash == Single) { return Es2ValueType.Single; }
            if (hash == String) { return Es2ValueType.String; }
            if (hash == Color) { return Es2ValueType.Color; }
            return Es2ValueType.Unknown;
        }
    }
}
