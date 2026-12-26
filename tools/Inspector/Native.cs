using Iced.Intel;
using LibCpp2IL;
using Mono.Cecil;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

// Reads the native code in GameAssembly.dll, named after the unhollowed methods.
sealed class Native
{
    const long ImageBase = 0x180000000;
    const int MaxMethodSize = 20000;

    readonly byte[] raw;
    readonly SortedDictionary<long, string> names = new();
    readonly long[] addresses;

    public Native(string game)
    {
        string assembly = Path.Combine(game, "GameAssembly.dll");
        TextWriter output = Console.Out;
        Console.SetOut(TextWriter.Null);
        LibCpp2IlMain.LoadFromFile(assembly, Path.Combine(game, "Crab Game_Data", "il2cpp_data", "Metadata", "global-metadata.dat"), new[] { 2020, 3, 21 });
        Console.SetOut(output);

        raw = File.ReadAllBytes(assembly);
        ReadNames(Path.Combine(game, "BepInEx", "unhollowed"));
        addresses = names.Keys.ToArray();
    }

    // Unhollower writes the address of every method to MethodAddressToToken.db: a header,
    // the assembly names, all addresses, then a (token, assembly) pair for each address.
    void ReadNames(string unhollowed)
    {
        using BinaryReader reader = new(File.OpenRead(Path.Combine(unhollowed, "MethodAddressToToken.db")));
        reader.ReadInt32();
        reader.ReadInt32();
        int assemblyCount = reader.ReadInt32(), methodCount = reader.ReadInt32(), dataOffset = reader.ReadInt32();

        ModuleDefinition[] modules = Enumerable.Range(0, assemblyCount)
            .Select(_ => Path.Combine(unhollowed, reader.ReadString().Split(',')[0] + ".dll"))
            .ToArray()
            .Select(path => File.Exists(path) ? ModuleDefinition.ReadModule(path) : null)
            .ToArray();

        reader.BaseStream.Position = dataOffset;
        long[] pointers = Enumerable.Range(0, methodCount).Select(_ => reader.ReadInt64()).ToArray();
        foreach (long pointer in pointers)
        {
            int token = reader.ReadInt32();
            ModuleDefinition module = modules[reader.ReadInt32()];
            names[pointer] = Try(() => module?.LookupToken(token)) is MethodDefinition m ? $"{m.DeclaringType.Name}::{m.Name}" : "?";
        }
    }

    public void Disassemble(string type, Regex method)
    {
        foreach ((long rva, string name) in names.Where(n => n.Value.StartsWith(type + "::") && method.IsMatch(n.Value[(type.Length + 2)..])))
        {
            Console.WriteLine($"\n==== {name} rva {rva:X}");
            Decoder decoder = Decoder.Create(64, new ByteArrayCodeReader(raw, (int)FileOffset(rva), (int)Size(rva)));
            decoder.IP = (ulong)(ImageBase + rva);
            IntelFormatter formatter = new();
            StringOutput text = new();

            while (decoder.IP < (ulong)(ImageBase + rva + Size(rva)))
            {
                Instruction instruction = decoder.Decode();
                if (instruction.Mnemonic == Mnemonic.Int3)
                    break;
                formatter.Format(instruction, text);
                Console.WriteLine($"{(long)instruction.IP - ImageBase:X}: {text.ToStringAndReset()}{Comment(instruction)}");
            }
        }
    }

    string Comment(Instruction instruction)
    {
        if ((instruction.IsCallNear || instruction.IsJmpNear) && names.TryGetValue((long)instruction.NearBranchTarget - ImageBase, out string name))
            return $" ; {name}";
        if (!instruction.IsIPRelativeMemoryOperand)
            return "";

        ulong address = instruction.IPRelativeMemoryAddress;
        if (instruction.MemorySize == MemorySize.Float32)
            return $" ; {BitConverter.ToSingle(raw, (int)FileOffset((long)address - ImageBase))}";
        MetadataUsage usage = Try(() => LibCpp2IlMain.GetAnyGlobalByAddress(address));
        return usage == null ? "" : $" ; {usage.Type} {Try(() => usage.Value)}";
    }

    // Methods that call or jump straight to the address.
    public void Callers(long target)
    {
        foreach ((long rva, string name) in names)
        {
            long start = Try(() => FileOffset(rva)), end = start + Size(rva) - 5;
            for (long i = start; start > 0 && i <= end; i++)
                if (raw[i] is 0xE8 or 0xE9 && rva + (i - start) + 5 + BitConverter.ToInt32(raw, (int)i + 1) == target)
                    Console.WriteLine($"{name} +{i - start:X}");
        }
    }

    // Field offsets of every class with a field of this name, to make sense of [rcx+28h].
    public void Fields(string field)
    {
        foreach (var type in LibCpp2IlMain.TheMetadata.typeDefs)
        {
            var fields = Try(() => type.Fields);
            if (fields == null || fields.All(f => f.Name != field))
                continue;

            Console.WriteLine(type.FullName);
            for (int i = 0; i < fields.Length; i++)
            {
                bool isStatic = type.FieldAttributes[i].HasFlag(System.Reflection.FieldAttributes.Static);
                int offset = LibCpp2IlMain.Binary.GetFieldOffsetFromIndex(type.TypeIndex, i, fields[i].FieldIndex, type.IsValueType, isStatic);
                Console.WriteLine($"  {offset:X} {(isStatic ? "static " : "")}{fields[i].FieldType} {fields[i].Name}");
            }
        }
    }

    static long FileOffset(long rva) => LibCpp2IlMain.Binary.MapVirtualAddressToRaw((ulong)(ImageBase + rva));

    // Up to the next known method.
    long Size(long rva)
    {
        int next = Array.BinarySearch(addresses, rva) + 1;
        return Math.Min(next < addresses.Length ? addresses[next] - rva : 3000, MaxMethodSize);
    }

    static T Try<T>(Func<T> read)
    {
        try { return read(); }
        catch { return default; }
    }
}
