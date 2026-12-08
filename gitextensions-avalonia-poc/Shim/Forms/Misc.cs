using System.Collections;
using System.ComponentModel;
using Avalonia.Input;

namespace System.Windows.Forms;

public interface IWin32Window { IntPtr Handle { get; } }
public interface IContainerControl { Control? ActiveControl { get; set; } bool ActivateControl(Control active); }
public interface IButtonControl { DialogResult DialogResult { get; set; } void NotifyDefault(bool value); void PerformClick(); }
public interface IDataObject
{
    object? GetData(string format);
    object? GetData(Type format);
    bool GetDataPresent(string format);
    bool GetDataPresent(Type format);
    string[] GetFormats();
    void SetData(object? data);
    void SetData(string format, object? data);
}

public struct Message
{
    public IntPtr HWnd { get; set; }
    public int Msg { get; set; }
    public IntPtr WParam { get; set; }
    public IntPtr LParam { get; set; }
    public IntPtr Result { get; set; }
    public object? GetLParam(Type cls) => null;
    public static Message Create(IntPtr hWnd, int msg, IntPtr wparam, IntPtr lparam) => new() { HWnd = hWnd, Msg = msg, WParam = wparam, LParam = lparam };
}

public class CreateParams
{
    public string? ClassName { get; set; }
    public string? Caption { get; set; }
    public int Style { get; set; }
    public int ExStyle { get; set; }
    public int ClassStyle { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public IntPtr Parent { get; set; }
    public object? Param { get; set; }
}

public class AccessibleObject
{
    public AccessibleObject() { }
    internal AccessibleObject(Control owner) { Owner = owner; }
    internal Control? Owner { get; }
    public virtual string? Name { get => Owner?.AccessibleName; set { } }
    public virtual string? Description => Owner?.AccessibleDescription;
    public virtual AccessibleRole Role => Owner?.AccessibleRole ?? AccessibleRole.Default;
    public virtual string? Value { get; set; }
    public virtual AccessibleObject? Parent => null;
    public virtual Rectangle Bounds => Owner?.Bounds ?? Rectangle.Empty;
    public virtual AccessibleStates State => AccessibleStates.None;
    public virtual int GetChildCount() => 0;
    public virtual AccessibleObject? GetChild(int index) => null;
}

public class ControlBindingsCollection : IEnumerable
{
    private readonly List<Binding> _items = [];
    public int Count => _items.Count;
    public Binding Add(string propertyName, object dataSource, string dataMember) { Binding b = new(propertyName, dataSource, dataMember); _items.Add(b); return b; }
    public Binding Add(string propertyName, object dataSource, string dataMember, bool formattingEnabled, DataSourceUpdateMode updateMode) => Add(propertyName, dataSource, dataMember);
    public void Add(Binding binding) => _items.Add(binding);
    public void Clear() => _items.Clear();
    public IEnumerator GetEnumerator() => _items.GetEnumerator();
}

public class Binding
{
    public Binding(string propertyName, object? dataSource, string? dataMember, bool formattingEnabled) : this(propertyName, dataSource, dataMember) { }
    public Binding(string propertyName, object? dataSource, string? dataMember) { PropertyName = propertyName; DataSource = dataSource; }
    public Binding(string propertyName, object? dataSource, string? dataMember, bool formattingEnabled, DataSourceUpdateMode updateMode) : this(propertyName, dataSource, dataMember) { }
    public string PropertyName { get; }
    public object? DataSource { get; }
}

public class BindingContext { }

/// <summary>Cursor wrapping an Avalonia standard cursor.</summary>
public sealed class Cursor : IDisposable
{
    internal Cursor(StandardCursorType type) { Type = type; }
    public Cursor(IntPtr handle) { Type = StandardCursorType.Arrow; }
    public Cursor(Stream stream) { Type = StandardCursorType.Arrow; }
    internal StandardCursorType Type { get; }
    public IntPtr Handle => IntPtr.Zero;
    public static Cursor? Current { get; set; }
    public static void Show() { }
    public static void Hide() { }
    public static Point Position { get => InputState.ScreenPosition; set { } }
    public Size Size => new(32, 32);
    internal Avalonia.Input.Cursor ToAvalonia() => new(Type);
    public void Dispose() { }
}

public static class Cursors
{
    public static Cursor Default { get; } = new(StandardCursorType.Arrow);
    public static Cursor Arrow => Default;
    public static Cursor WaitCursor { get; } = new(StandardCursorType.Wait);
    public static Cursor AppStarting { get; } = new(StandardCursorType.AppStarting);
    public static Cursor Hand { get; } = new(StandardCursorType.Hand);
    public static Cursor IBeam { get; } = new(StandardCursorType.Ibeam);
    public static Cursor Cross { get; } = new(StandardCursorType.Cross);
    public static Cursor No { get; } = new(StandardCursorType.No);
    public static Cursor Help { get; } = new(StandardCursorType.Help);
    public static Cursor SizeAll { get; } = new(StandardCursorType.SizeAll);
    public static Cursor SizeNS { get; } = new(StandardCursorType.SizeNorthSouth);
    public static Cursor SizeWE { get; } = new(StandardCursorType.SizeWestEast);
    public static Cursor HSplit { get; } = new(StandardCursorType.SizeNorthSouth);
    public static Cursor VSplit { get; } = new(StandardCursorType.SizeWestEast);
    public static Cursor UpArrow { get; } = new(StandardCursorType.UpArrow);
}

public class Screen
{
    private Screen(Rectangle bounds) { Bounds = bounds; WorkingArea = bounds; }
    public Rectangle Bounds { get; }
    public Rectangle WorkingArea { get; }
    public bool Primary => true;
    public string DeviceName => "Display1";
    public int BitsPerPixel => 32;
    public static Screen PrimaryScreen { get; } = new(new Rectangle(0, 0, 1920, 1080));
    public static Screen[] AllScreens => [PrimaryScreen];
    public static Screen FromControl(Control control) => PrimaryScreen;
    public static Screen FromPoint(Point point) => PrimaryScreen;
    public static Screen FromRectangle(Rectangle rect) => PrimaryScreen;
    public static Screen FromHandle(IntPtr hwnd) => PrimaryScreen;
    public static Rectangle GetWorkingArea(Control ctl) => PrimaryScreen.WorkingArea;
    public static Rectangle GetWorkingArea(Point pt) => PrimaryScreen.WorkingArea;
    public static Rectangle GetWorkingArea(Rectangle rect) => PrimaryScreen.WorkingArea;
    public static Rectangle GetBounds(Control ctl) => PrimaryScreen.Bounds;
    public static Rectangle GetBounds(Point pt) => PrimaryScreen.Bounds;
}

public static class SystemInformation
{
    public static int DoubleClickTime => 500;
    public static Size DoubleClickSize => new(4, 4);
    public static Size DragSize => new(4, 4);
    public static int VerticalScrollBarWidth => 17;
    public static int HorizontalScrollBarHeight => 17;
    public static Size SmallIconSize => new(16, 16);
    public static Size IconSize => new(32, 32);
    public static Size BorderSize => new(1, 1);
    public static Size Border3DSize => new(2, 2);
    public static Size FrameBorderSize => new(4, 4);
    public static int CaptionHeight => 23;
    public static int MenuHeight => 20;
    public static int MouseWheelScrollLines => 3;
    public static int MouseWheelScrollDelta => 120;
    public static int MouseHoverTime => 400;
    public static bool HighContrast => false;
    public static bool TerminalServerSession => false;
    public static Rectangle VirtualScreen => Screen.PrimaryScreen.Bounds;
    public static Rectangle WorkingArea => Screen.PrimaryScreen.WorkingArea;
    public static Size PrimaryMonitorSize => Screen.PrimaryScreen.Bounds.Size;
    public static int VerticalScrollBarArrowHeight => 17;
    public static int HorizontalScrollBarArrowWidth => 17;
    public static int CaretWidth => 1;
    public static PowerStatus PowerStatus => new();
    public static string UserName => Environment.UserName;
    public static string ComputerName => Environment.MachineName;
    public static int MonitorCount => 1;
}

public class PowerStatus
{
    public PowerLineStatus PowerLineStatus => PowerLineStatus.Online;
}
