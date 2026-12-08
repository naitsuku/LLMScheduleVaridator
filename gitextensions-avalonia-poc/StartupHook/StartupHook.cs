using System.Reflection;
using System.Runtime.InteropServices;

/// <summary>
/// DOTNET_STARTUP_HOOKS entry point: redirects P/Invokes into Windows system DLLs to a no-op native library,
/// so that unguarded Win32 calls in upstream code do not crash on macOS/Linux. (PoC only — every such call site
/// needs a proper OperatingSystem.IsWindows() guard or a cross-platform implementation.)
/// </summary>
internal static class StartupHook
{
    private static readonly HashSet<string> s_windowsLibraries = new(StringComparer.OrdinalIgnoreCase)
    {
        "user32", "kernel32", "gdi32", "comctl32", "imm32", "ntdll", "ole32", "shlwapi", "uxtheme", "wininet", "shell32", "dwmapi", "advapi32",
    };

    private static IntPtr s_stub;

    public static void Initialize()
    {
        string stubPath = Environment.GetEnvironmentVariable("GE_WIN32STUB") ?? Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsMacOS() ? "libgewin32stub.dylib" : "libgewin32stub.so");
        if (OperatingSystem.IsWindows() || !File.Exists(stubPath)) return;
        s_stub = NativeLibrary.Load(stubPath);
        AppDomain.CurrentDomain.AssemblyLoad += (_, e) => Register(e.LoadedAssembly);
        foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies()) Register(a);
    }

    private static void Register(Assembly assembly)
    {
        if (assembly.IsDynamic) return;
        try
        {
            NativeLibrary.SetDllImportResolver(assembly, (name, _, _) =>
            {
                string baseName = Path.GetFileNameWithoutExtension(name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) ? name : name + ".dll");
                return s_windowsLibraries.Contains(baseName) ? s_stub : IntPtr.Zero;
            });
        }
        catch (InvalidOperationException) { /* resolver already set */ }
    }
}
