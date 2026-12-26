using Mono.Cecil;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;

string game = typeof(Native).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().First(a => a.Key == "GameDir").Value;
if (args.Length < 2)
{
    Console.WriteLine("find <regex> | type <class> | dis <class> <method regex> | callers <rva> | fields <field name>");
    return;
}

using var module = ModuleDefinition.ReadModule(Path.Combine(game, "BepInEx", "unhollowed", "Assembly-CSharp.dll"));

// Methods with _PDM_ in the name are decoys left by the obfuscator.
bool Shown(MethodDefinition m) => !m.IsGetter && !m.IsSetter && !m.Name.Contains("_PDM_");
string Parameters(MethodDefinition m) => string.Join(", ", m.Parameters.Select(p => p.ParameterType.Name));

switch (args[0])
{
    case "find":
        Regex search = new(args[1], RegexOptions.IgnoreCase);
        foreach (TypeDefinition type in module.GetTypes())
        {
            if (search.IsMatch(type.Name))
                Console.WriteLine($"class {type.FullName}");
            foreach (PropertyDefinition p in type.Properties.Where(p => search.IsMatch(p.Name)))
                Console.WriteLine($"{type.FullName}: {p.PropertyType.Name} {p.Name}");
            foreach (MethodDefinition m in type.Methods.Where(m => Shown(m) && search.IsMatch(m.Name)))
                Console.WriteLine($"{type.FullName}: {m.ReturnType.Name} {m.Name}({Parameters(m)})");
        }
        break;

    case "type":
        foreach (TypeDefinition type in module.GetTypes().Where(t => t.Name == args[1]))
        {
            Console.WriteLine($"{type.FullName} : {type.BaseType?.FullName}");
            foreach (FieldDefinition f in type.Fields.Where(f => type.IsEnum && f.HasConstant))
                Console.WriteLine($"  {f.Name} = {f.Constant}");
            foreach (PropertyDefinition p in type.Properties)
                Console.WriteLine($"  {p.PropertyType.FullName} {p.Name}");
            foreach (MethodDefinition m in type.Methods.Where(Shown))
                Console.WriteLine($"  {(m.IsStatic ? "static " : "")}{m.ReturnType.Name} {m.Name}({Parameters(m)})");
        }
        break;

    case "dis":
        new Native(game).Disassemble(args[1], new Regex(args.Length > 2 ? args[2] : "."));
        break;

    case "callers":
        new Native(game).Callers(Convert.ToInt64(args[1], 16));
        break;

    case "fields":
        new Native(game).Fields(args[1]);
        break;
}
