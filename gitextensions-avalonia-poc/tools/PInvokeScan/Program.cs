// Lists every P/Invoke (module!entry) declared in the given assemblies.
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

var set = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
foreach (string path in args)
{
    try
    {
        using var fs = File.OpenRead(path);
        using var pe = new PEReader(fs);
        if (!pe.HasMetadata) continue;
        var md = pe.GetMetadataReader();
        foreach (var h in md.MethodDefinitions)
        {
            var m = md.GetMethodDefinition(h);
            var imp = m.GetImport();
            if (imp.Module.IsNil) continue;
            string module = md.GetString(md.GetModuleReference(imp.Module).Name);
            string entry = imp.Name.IsNil ? md.GetString(m.Name) : md.GetString(imp.Name);
            set.Add($"{Path.GetFileName(path)}\t{module}\t{entry}");
        }
    }
    catch { }
}
foreach (var s in set) Console.WriteLine(s);
