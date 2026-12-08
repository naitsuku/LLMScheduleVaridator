using System.Reflection;
// usage: TypeList <dll> <regex> [member-regex]
var dir = Path.GetDirectoryName(args[0])!;
var paths = Directory.GetFiles(dir, "*.dll").Concat(Directory.GetFiles(System.Runtime.InteropServices.RuntimeEnvironment.GetRuntimeDirectory(), "*.dll"));
using var mlc = new MetadataLoadContext(new PathAssemblyResolver(paths.GroupBy(Path.GetFileName).Select(g => g.First())));
var asm = mlc.LoadFromAssemblyPath(args[0]);
var re = new System.Text.RegularExpressions.Regex(args[1]);
foreach (var t in asm.GetExportedTypes().Where(t => re.IsMatch(t.FullName!)))
{
    Console.WriteLine(t.FullName);
    if (args.Length > 2) foreach (var m in t.GetMembers(BindingFlags.Public|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly).Where(m => System.Text.RegularExpressions.Regex.IsMatch(m.Name, args[2]))) Console.WriteLine("   " + m);
}
