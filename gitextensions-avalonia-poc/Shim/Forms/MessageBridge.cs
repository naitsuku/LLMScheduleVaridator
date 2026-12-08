using System.Collections.Concurrent;
using System.Runtime.InteropServices;

namespace System.Windows.Forms;

/// <summary>
/// Routes Win32 <c>SendMessage</c> calls made by application code (through the Win32 stub library) to the shim
/// control that owns the fake window handle. This is what lets e.g. RichEdit EM_SETCHARFORMAT formatting work.
/// </summary>
internal static unsafe class MessageBridge
{
    private static readonly ConcurrentDictionary<IntPtr, WeakReference<Control>> s_controls = new();
    private static bool s_installed;

    public static void Register(IntPtr handle, Control control)
    {
        Install();
        s_controls[handle] = new WeakReference<Control>(control);
    }

    public static void Unregister(IntPtr handle) => s_controls.TryRemove(handle, out _);

    private static void Install()
    {
        if (s_installed) return;
        s_installed = true;
        string? path = Environment.GetEnvironmentVariable("GE_WIN32STUB");
        if (OperatingSystem.IsWindows() || string.IsNullOrEmpty(path) || !File.Exists(path)) return;
        try
        {
            IntPtr lib = NativeLibrary.Load(path);
            if (NativeLibrary.TryGetExport(lib, "ge_set_sendmessage", out IntPtr setter))
            {
                ((delegate* unmanaged<delegate* unmanaged<IntPtr, uint, IntPtr, IntPtr, IntPtr>, void>)setter)(&Dispatch);
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[shim] message bridge not installed: {ex.Message}");
        }
    }

    [UnmanagedCallersOnly]
    private static IntPtr Dispatch(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        try
        {
            return s_controls.TryGetValue(hwnd, out WeakReference<Control>? r) && r.TryGetTarget(out Control? c)
                ? c.OnBridgedMessage((int)msg, wParam, lParam)
                : IntPtr.Zero;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[shim] SendMessage 0x{msg:X} failed: {ex}");
            return IntPtr.Zero;
        }
    }
}
