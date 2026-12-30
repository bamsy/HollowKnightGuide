using System;
using System.Linq;
using Mono.Cecil;

// Lists the fields (F), methods (M) and properties (P) of classes in one of the game's DLLs, without running it.
// Usage: dump Assembly-CSharp.dll PlayerData [more classes]
var assembly = AssemblyDefinition.ReadAssembly(args[0]);
foreach (string name in args.Skip(1))
{
    var type = assembly.MainModule.Types.FirstOrDefault(x => x.FullName == name);
    if (type == null)
    {
        Console.Error.WriteLine("There is no class " + name);
        return 1;
    }
    Console.WriteLine("## " + name);
    foreach (var field in type.Fields)
        Console.WriteLine($"F {(field.IsPublic ? "+" : "-")} {field.FieldType.FullName} {field.Name}");
    foreach (var method in type.Methods.Where(x => x.IsPublic))
        Console.WriteLine("M " + method.FullName);
    foreach (var property in type.Properties)
        Console.WriteLine("P " + property.FullName);
}
return 0;
