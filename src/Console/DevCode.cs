using System;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

namespace NorasJalopyMods
{
    // jit code <type> <method> <offset> [before] [after]: the machine code around a call site of a
    // compiled method, for the crash analysis of the 64-bit Mono JIT (docs/mono-runtime.md). Crash dumps
    // name a managed method and the offset of the return address; this reads the bytes before it,
    // decodes the call that ends there (E8 rel32 = direct call with a 32-bit displacement;
    // 49 BB imm64 + 41 FF D3 = call through r11 with a full address), and follows the target one step
    // (a stub that starts with a call or jump is decoded the same way). Addresses are printed with
    // their distance from the startup code (String.Concat, compiled when the runtime started) and
    // from the root domain. The method is compiled first if it has not run yet (function pointer).
    // Reads memory only. Debug console only.
    internal static class DevCode
    {
        const double MiB = 1024.0 * 1024.0;

        [DllImport("mono")] static extern IntPtr mono_get_root_domain();

        internal static string Run(string[] a)
        {
            if (a.Length < 4) { return DevHelp.Usage("jit code"); }
            MethodBase method = FindMethod(a[1], a[2]);
            if (method == null) { return "no method " + a[2] + " in a type named like " + a[1]; }
            if (a[3].ToLowerInvariant() == "scan") { return Scan(method, a.Length > 4 ? a[4] : "0x1800"); }
            int offset;
            if (!TryHex(a[3], out offset)) { return "offset: hex like 0x1598 or decimal, or scan"; }
            int before = a.Length > 4 ? int.Parse(a[4], CultureInfo.InvariantCulture) : 24;
            int after = a.Length > 5 ? int.Parse(a[5], CultureInfo.InvariantCulture) : 8;
            long code = method.MethodHandle.GetFunctionPointer().ToInt64();
            long startup = typeof(string).GetMethod("Concat", new[] { typeof(string), typeof(string) }).MethodHandle.GetFunctionPointer().ToInt64();
            long domain = 0;
            try { domain = mono_get_root_domain().ToInt64(); } catch (Exception) { }
            var sb = new StringBuilder();
            sb.Append(method.DeclaringType.FullName).Append('.').Append(method.Name).Append(" code at ").Append(Hex(code))
              .Append(" (").Append(Mb(code)).Append(" MiB); startup code ").Append(Hex(startup)).Append("; root domain ").Append(Hex(domain));
            long site = code + offset;
            sb.Append("\nbytes ").Append(Hex(site - before)).Append("..").Append(Hex(site + after)).Append(" (| = offset):\n  ").Append(Dump(site - before, before, after));
            long target;
            string kind = DecodeCallEndingAt(site, out target);
            sb.Append("\ncall ending at +").Append(offset.ToString("X", CultureInfo.InvariantCulture)).Append(": ").Append(kind);
            if (target != 0)
            {
                sb.Append(" -> ").Append(Describe(target, site, startup, domain));
                sb.Append("\ntarget bytes: ").Append(Dump(target, 0, 24));
                long next;
                string step = DecodeAt(target, out next);
                sb.Append("\ntarget starts with: ").Append(step);
                if (next != 0) { sb.Append(" -> ").Append(Describe(next, target, startup, domain)); }
            }
            return sb.ToString();
        }

        // Every mov r11, imm64 + call r11 in the first length bytes of the method, with the address it
        // holds and how that target starts; the call sites of a method that has not run yet still
        // point at their stubs. E8 calls are counted (their targets lie below 4 GiB by construction).
        static string Scan(MethodBase method, string lengthText)
        {
            int length;
            if (!TryHex(lengthText, out length)) { return "length: hex or decimal"; }
            long code = method.MethodHandle.GetFunctionPointer().ToInt64();
            long startup = typeof(string).GetMethod("Concat", new[] { typeof(string), typeof(string) }).MethodHandle.GetFunctionPointer().ToInt64();
            long domain = 0;
            try { domain = mono_get_root_domain().ToInt64(); } catch (Exception) { }
            var sb = new StringBuilder();
            sb.Append(method.DeclaringType.FullName).Append('.').Append(method.Name).Append(" code at ").Append(Hex(code)).Append("; startup code ").Append(Hex(startup)).Append("; root domain ").Append(Hex(domain));
            int movCalls = 0, e8 = 0, above4 = 0;
            for (int i = 0; i + 13 <= length; i++)
            {
                long at = code + i;
                if (Byte(at) == 0xE8) { e8++; }
                if (Byte(at) != 0x49 || Byte(at + 1) != 0xBB || Byte(at + 10) != 0x41 || Byte(at + 11) != 0xFF || Byte(at + 12) != 0xD3) { continue; }
                long target = Long(at + 2);
                movCalls++;
                if ((target >> 32) != 0) { above4++; }
                long next;
                string step = target > 0x10000 && (target >> 32) < 0x100 ? DecodeAt(target, out next) : "not read";
                if (movCalls <= 40)
                {
                    sb.Append("\n  +").Append((i + 13).ToString("X", CultureInfo.InvariantCulture)).Append(" -> ").Append(Hex(target))
                      .Append(" (").Append(((target - startup) / MiB).ToString("0", CultureInfo.InvariantCulture)).Append(" MiB from startup; ").Append(step).Append(")");
                }
            }
            sb.Append("\n").Append(movCalls).Append(" mov r11 calls (").Append(above4).Append(" with a target above 4 GiB), ").Append(e8).Append(" E8 bytes (calls or data) in ").Append(Hex(length)).Append(" bytes");
            return sb.ToString();
        }

        static MethodBase FindMethod(string typeName, string name)
        {
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try { types = asm.GetTypes(); } catch (ReflectionTypeLoadException e) { types = e.Types; }
                foreach (Type t in types)
                {
                    if (t == null || (t.FullName != typeName && t.Name != typeName)) { continue; }
                    const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
                    foreach (MethodInfo m in t.GetMethods(all)) { if (m.Name == name && !m.IsAbstract && !m.ContainsGenericParameters) { return m; } }
                }
            }
            return null;
        }

        // The call whose return address is site: E8 rel32 (5 bytes) or 41 FF D3 (call r11) after
        // 49 BB imm64 (mov r11, imm64).
        static string DecodeCallEndingAt(long site, out long target)
        {
            target = 0;
            if (Byte(site - 5) == 0xE8)
            {
                int rel = Int(site - 4);
                target = site + rel;
                return "E8 rel32 " + rel.ToString(CultureInfo.InvariantCulture) + " (" + (rel / MiB).ToString("0.0", CultureInfo.InvariantCulture) + " MiB)";
            }
            if (Byte(site - 3) == 0x41 && Byte(site - 2) == 0xFF && Byte(site - 1) == 0xD3)
            {
                if (Byte(site - 13) == 0x49 && Byte(site - 12) == 0xBB) { target = Long(site - 11); return "mov r11, imm64; call r11"; }
                return "call r11 (no mov r11, imm64 right before)";
            }
            if (Byte(site - 2) == 0xFF) { return "indirect call FF /2 (register)"; }
            if (Byte(site - 6) == 0xFF && Byte(site - 5) == 0x15) { return "call [rip+disp32]"; }
            return "no known call form ends here";
        }

        // The first instruction of a stub: call/jump rel32, or mov r11, imm64 followed by jmp/call r11.
        static string DecodeAt(long at, out long next)
        {
            next = 0;
            byte b = Byte(at);
            if (b == 0xE8 || b == 0xE9)
            {
                int rel = Int(at + 1);
                next = at + 5 + rel;
                return (b == 0xE8 ? "E8 call" : "E9 jmp") + " rel32 " + rel.ToString(CultureInfo.InvariantCulture) + " (" + (rel / MiB).ToString("0.0", CultureInfo.InvariantCulture) + " MiB)";
            }
            if (b == 0xFF && Byte(at + 1) == 0x15)
            {
                int disp = Int(at + 2);
                next = Long(at + 6 + disp);
                return "call [rip+" + disp.ToString(CultureInfo.InvariantCulture) + "] (full address stored in the stub)";
            }
            if (b == 0x49 && Byte(at + 1) == 0xBB)
            {
                next = Long(at + 2);
                return "mov r11, imm64 then " + (Byte(at + 10) == 0x41 && Byte(at + 11) == 0xFF ? (Byte(at + 12) == 0xE3 ? "jmp r11" : "call r11") : "?");
            }
            return "no call or jump (a method body)";
        }

        static string Describe(long address, long from, long startup, long domain)
        {
            return Hex(address) + " (" + Mb(address) + " MiB; " + ((address - from) / MiB).ToString("0.0", CultureInfo.InvariantCulture) + " MiB from the call; "
                + ((address - startup) / MiB).ToString("0.0", CultureInfo.InvariantCulture) + " MiB from the startup code"
                + (domain != 0 ? "; root domain " + (address - domain >= 0 ? "+" : "") + Hex(address - domain) : "") + ")";
        }

        static string Dump(long start, int before, int after)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < before + after; i++)
            {
                if (i == before && before > 0) { sb.Append("| "); }
                sb.Append(Byte(start + i).ToString("X2", CultureInfo.InvariantCulture)).Append(' ');
            }
            return sb.ToString().TrimEnd();
        }

        static bool TryHex(string s, out int value)
        {
            if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) { return int.TryParse(s.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out value); }
            return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        }

        static byte Byte(long at) => Marshal.ReadByte(new IntPtr(at));
        static int Int(long at) => Marshal.ReadInt32(new IntPtr(at));
        static long Long(long at) => Marshal.ReadInt64(new IntPtr(at));
        static string Hex(long v) => (v < 0 ? "-0x" + (-v).ToString("X", CultureInfo.InvariantCulture) : "0x" + v.ToString("X", CultureInfo.InvariantCulture));
        static string Mb(long v) => (v / MiB).ToString("0", CultureInfo.InvariantCulture);
    }
}
