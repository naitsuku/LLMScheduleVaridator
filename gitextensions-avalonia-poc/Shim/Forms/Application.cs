using System.ComponentModel;
using System.Reflection;
using System.Windows.Forms.VisualStyles;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Simple;
using Avalonia.Threading;
using AC = Avalonia.Controls;

namespace System.Windows.Forms;

/// <summary>Avalonia application hosting WinForms-shim windows.</summary>
public class ShimAvaloniaApp : Avalonia.Application
{
    public override void Initialize()
    {
        Styles.Add(new SimpleTheme());
        RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Light;
    }
}

public static class Application
{
    private static bool s_started;
    private static readonly List<Form> s_openForms = [];

    /// <summary>Configures Avalonia for a desktop run unless a host (e.g. a headless test) already did.</summary>
    public static void EnsureAvalonia()
    {
        if (s_started || Avalonia.Application.Current is not null) { s_started = true; return; }
        Avalonia.AppBuilder builder = Avalonia.AppBuilderDesktopExtensions.UsePlatformDetect(Avalonia.AppBuilder.Configure<ShimAvaloniaApp>());
        if (Environment.GetEnvironmentVariable("GE_SOFTWARE_RENDERING") == "1")
        {
            builder = builder.With(new Avalonia.X11PlatformOptions { RenderingMode = [Avalonia.X11RenderingMode.Software] });
        }

        if (Environment.GetEnvironmentVariable("GE_AVALONIA_LOG") is { Length: > 0 } level)
        {
            System.Diagnostics.Trace.Listeners.Add(new System.Diagnostics.ConsoleTraceListener(useErrorStream: true));
            builder = Avalonia.LoggingExtensions.LogToTrace(builder, Enum.Parse<Avalonia.Logging.LogEventLevel>(level));
        }

        builder.SetupWithoutStarting();
        s_started = true;
    }

    public static void Run(Form mainForm)
    {
        EnsureAvalonia();
        CancellationTokenSource cts = new();
        mainForm.FormClosed += (_, _) => cts.Cancel();
        mainForm.Show();
        RunLoop(cts.Token);
    }

    public static void Run() { EnsureAvalonia(); RunLoop(CancellationToken.None); }
    public static void Run(ApplicationContext context) { if (context.MainForm is { } f) Run(f); else Run(); }
    public static void Exit() => Environment.Exit(0);
    public static void Exit(CancelEventArgs? e) => Exit();
    public static void ExitThread() { }
    public static void DoEvents() => Dispatcher.UIThread.RunJobs();
    public static void EnableVisualStyles() => EnsureAvalonia();
    public static void SetCompatibleTextRenderingDefault(bool defaultValue) { }
    public static bool SetHighDpiMode(HighDpiMode highDpiMode) => true;
    public static void SetDefaultFont(Font font) { }
    public static void SetColorMode(SystemColorMode colorMode) { ColorMode = colorMode; }
    public static SystemColorMode ColorMode { get; private set; }
    public static SystemColorMode SystemColorMode => SystemColorMode.Classic;
    public static bool IsDarkModeEnabled => false;
    public static void SetUnhandledExceptionMode(UnhandledExceptionMode mode) { }
    public static void SetUnhandledExceptionMode(UnhandledExceptionMode mode, bool threadScope) { }
    public static void AddMessageFilter(IMessageFilter value) { }
    public static void RemoveMessageFilter(IMessageFilter value) { }
    public static void OnThreadException(Exception t) { if (ThreadException is { } h) h(null, new ThreadExceptionEventArgs(t)); else throw t; }
    public static void RaiseIdle(EventArgs e) => Idle?.Invoke(null, e);
    public static FormCollection OpenForms { get; } = new();
    public static string ExecutablePath => Environment.ProcessPath ?? "";
    public static string StartupPath => AppContext.BaseDirectory;
    public static string ProductName => Assembly.GetEntryAssembly()?.GetName().Name ?? "";
    public static string ProductVersion => Assembly.GetEntryAssembly()?.GetName().Version?.ToString() ?? "";
    public static string CompanyName => "";
    public static string UserAppDataPath => Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
    public static string LocalUserAppDataPath => Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    public static string CommonAppDataPath => Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
    public static CultureInfo CurrentCulture { get => CultureInfo.CurrentCulture; set => CultureInfo.CurrentCulture = value; }
    /// <summary>True while a message loop (Application.Run or a modal dialog) is running on this thread.</summary>
    public static bool MessageLoop => s_loopDepth > 0;
    private static int s_loopDepth;
    internal static void RunLoop(CancellationToken token)
    {
        s_loopDepth++;
        try { Dispatcher.UIThread.MainLoop(token); }
        finally { s_loopDepth--; }
    }
    public static bool UseWaitCursor { get; set; }
    public static VisualStyleState VisualStyleState { get; set; } = VisualStyleState.ClientAndNonClientAreasEnabled;
    public static bool RenderWithVisualStyles => true;
    public static event EventHandler? Idle;
    public static event EventHandler? ApplicationExit;
    public static event ThreadExceptionEventHandler? ThreadException;
    public static event EventHandler? EnterThreadModal;
    public static event EventHandler? LeaveThreadModal;
    public static event EventHandler? ThreadExit;
}

public class FormCollection : ReadOnlyCollectionBase
{
    public Form? this[int index] => (Form?)InnerList[index];
    public Form? this[string? name] => InnerList.Cast<Form>().FirstOrDefault(f => f.Name == name);
}

public class ApplicationContext : IDisposable
{
    public ApplicationContext() { }
    public ApplicationContext(Form? mainForm) { MainForm = mainForm; }
    public Form? MainForm { get; set; }
    public object? Tag { get; set; }
    public void ExitThread() { }
    public void Dispose() { }
    public event EventHandler? ThreadExit;
}

public interface IMessageFilter { bool PreFilterMessage(ref Message m); }

/// <summary>Minimal message box: shows a modal shim form.</summary>
public static class MessageBox
{
    public static DialogResult Show(string? text) => Show(null, text, "", MessageBoxButtons.OK, MessageBoxIcon.None);
    public static DialogResult Show(string? text, string? caption) => Show(null, text, caption, MessageBoxButtons.OK, MessageBoxIcon.None);
    public static DialogResult Show(string? text, string? caption, MessageBoxButtons buttons) => Show(null, text, caption, buttons, MessageBoxIcon.None);
    public static DialogResult Show(string? text, string? caption, MessageBoxButtons buttons, MessageBoxIcon icon) => Show(null, text, caption, buttons, icon);
    public static DialogResult Show(string? text, string? caption, MessageBoxButtons buttons, MessageBoxIcon icon, MessageBoxDefaultButton defaultButton) => Show(null, text, caption, buttons, icon);
    public static DialogResult Show(string? text, string? caption, MessageBoxButtons buttons, MessageBoxIcon icon, MessageBoxDefaultButton defaultButton, MessageBoxOptions options) => Show(null, text, caption, buttons, icon);
    public static DialogResult Show(IWin32Window? owner, string? text) => Show(owner, text, "", MessageBoxButtons.OK, MessageBoxIcon.None);
    public static DialogResult Show(IWin32Window? owner, string? text, string? caption) => Show(owner, text, caption, MessageBoxButtons.OK, MessageBoxIcon.None);
    public static DialogResult Show(IWin32Window? owner, string? text, string? caption, MessageBoxButtons buttons) => Show(owner, text, caption, buttons, MessageBoxIcon.None);
    public static DialogResult Show(IWin32Window? owner, string? text, string? caption, MessageBoxButtons buttons, MessageBoxIcon icon, MessageBoxDefaultButton defaultButton) => Show(owner, text, caption, buttons, icon);
    public static DialogResult Show(IWin32Window? owner, string? text, string? caption, MessageBoxButtons buttons, MessageBoxIcon icon, MessageBoxDefaultButton defaultButton, MessageBoxOptions options) => Show(owner, text, caption, buttons, icon);

    public static DialogResult Show(IWin32Window? owner, string? text, string? caption, MessageBoxButtons buttons, MessageBoxIcon icon)
    {
        Form f = new() { Text = caption ?? "", FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, AutoSize = true, Padding = new Padding(12), MinimizeBox = false, MaximizeBox = false, ClientSize = new Size(320, 120) };
        Label l = new() { Text = text ?? "", AutoSize = true, MaximumSize = new Size(480, 0), Location = new Point(12, 12) };
        FlowLayoutPanel p = new() { FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Bottom, AutoSize = true };
        DialogResult[] results = buttons switch
        {
            MessageBoxButtons.OKCancel => [DialogResult.Cancel, DialogResult.OK],
            MessageBoxButtons.YesNo => [DialogResult.No, DialogResult.Yes],
            MessageBoxButtons.YesNoCancel => [DialogResult.Cancel, DialogResult.No, DialogResult.Yes],
            MessageBoxButtons.RetryCancel => [DialogResult.Cancel, DialogResult.Retry],
            MessageBoxButtons.AbortRetryIgnore => [DialogResult.Ignore, DialogResult.Retry, DialogResult.Abort],
            _ => [DialogResult.OK],
        };
        foreach (DialogResult r in results) p.Controls.Add(new Button { Text = r.ToString(), DialogResult = r });
        f.Controls.Add(l);
        f.Controls.Add(p);
        return f.ShowDialog(owner);
    }
}

public static class TextRenderer
{
    public static Size MeasureText(ReadOnlySpan<char> text, Font? font) => MeasureText(text.ToString(), font);
    public static Size MeasureText(ReadOnlySpan<char> text, Font? font, Size proposedSize) => MeasureText(text.ToString(), font, proposedSize);
    public static Size MeasureText(ReadOnlySpan<char> text, Font? font, Size proposedSize, TextFormatFlags flags) => MeasureText(text.ToString(), font, proposedSize, flags);
    public static Size MeasureText(IDeviceContext dc, ReadOnlySpan<char> text, Font? font, Size proposedSize, TextFormatFlags flags) => MeasureText(text.ToString(), font, proposedSize, flags);
    public static void DrawText(IDeviceContext dc, ReadOnlySpan<char> text, Font? font, Point pt, Color foreColor) => DrawText(dc, text.ToString(), font, pt, foreColor);
    public static void DrawText(IDeviceContext dc, ReadOnlySpan<char> text, Font? font, Point pt, Color foreColor, TextFormatFlags flags) => DrawText(dc, text.ToString(), font, pt, foreColor, flags);
    public static void DrawText(IDeviceContext dc, ReadOnlySpan<char> text, Font? font, Rectangle bounds, Color foreColor, TextFormatFlags flags) => DrawText(dc, text.ToString(), font, bounds, foreColor, flags);
    public static void DrawText(IDeviceContext dc, ReadOnlySpan<char> text, Font? font, Rectangle bounds, Color foreColor, Color backColor, TextFormatFlags flags) => DrawText(dc, text.ToString(), font, bounds, foreColor, backColor, flags);
    public static Size MeasureText(string? text, Font? font) => TextMetrics.MeasureInt(TextMetrics.StripMnemonic(text), font ?? Control.DefaultFont);
    public static Size MeasureText(string? text, Font? font, Size proposedSize) => TextMetrics.MeasureInt(TextMetrics.StripMnemonic(text), font ?? Control.DefaultFont, proposedSize.Width is > 0 and < int.MaxValue ? proposedSize.Width : 0);
    public static Size MeasureText(string? text, Font? font, Size proposedSize, TextFormatFlags flags) => MeasureText(text, font, (flags & TextFormatFlags.WordBreak) != 0 ? proposedSize : Size.Empty);
    public static Size MeasureText(IDeviceContext dc, string? text, Font? font) => MeasureText(text, font);
    public static Size MeasureText(IDeviceContext dc, string? text, Font? font, Size proposedSize) => MeasureText(text, font, proposedSize);
    public static Size MeasureText(IDeviceContext dc, string? text, Font? font, Size proposedSize, TextFormatFlags flags) => MeasureText(text, font, proposedSize, flags);
    public static void DrawText(IDeviceContext dc, string? text, Font? font, Point pt, Color foreColor) => Draw(dc, text, font, new Rectangle(pt, new Size(100000, 100000)), foreColor, TextFormatFlags.Default);
    public static void DrawText(IDeviceContext dc, string? text, Font? font, Point pt, Color foreColor, Color backColor) => DrawText(dc, text, font, pt, foreColor);
    public static void DrawText(IDeviceContext dc, string? text, Font? font, Point pt, Color foreColor, TextFormatFlags flags) => Draw(dc, text, font, new Rectangle(pt, new Size(100000, 100000)), foreColor, flags);
    public static void DrawText(IDeviceContext dc, string? text, Font? font, Rectangle bounds, Color foreColor) => Draw(dc, text, font, bounds, foreColor, TextFormatFlags.Default);
    public static void DrawText(IDeviceContext dc, string? text, Font? font, Rectangle bounds, Color foreColor, TextFormatFlags flags) => Draw(dc, text, font, bounds, foreColor, flags);
    public static void DrawText(IDeviceContext dc, string? text, Font? font, Rectangle bounds, Color foreColor, Color backColor, TextFormatFlags flags) => Draw(dc, text, font, bounds, foreColor, flags);

    private static void Draw(IDeviceContext dc, string? text, Font? font, Rectangle bounds, Color color, TextFormatFlags flags)
    {
        if (dc is not Graphics g || string.IsNullOrEmpty(text)) return;
        StringAlignment h = (flags & TextFormatFlags.HorizontalCenter) != 0 ? StringAlignment.Center : (flags & TextFormatFlags.Right) != 0 ? StringAlignment.Far : StringAlignment.Near;
        StringAlignment v = (flags & TextFormatFlags.VerticalCenter) != 0 ? StringAlignment.Center : (flags & TextFormatFlags.Bottom) != 0 ? StringAlignment.Far : StringAlignment.Near;
        bool wrap = (flags & TextFormatFlags.WordBreak) != 0 && (flags & TextFormatFlags.SingleLine) == 0;
        bool ellipsis = (flags & (TextFormatFlags.EndEllipsis | TextFormatFlags.WordEllipsis | TextFormatFlags.PathEllipsis)) != 0;
        string s = (flags & TextFormatFlags.NoPrefix) != 0 ? text : TextMetrics.StripMnemonic(text);
        Avalonia.Rect r = new(bounds.X, bounds.Y, Math.Max(0, bounds.Width), Math.Max(0, bounds.Height));
        g.DrawText(s, font ?? Control.DefaultFont, color, r, h, v, wrap, ellipsis);
    }
}

public class Timer : Component
{
    private DispatcherTimer? _timer;
    public Timer() { }
    public Timer(IContainer container) : this() { container.Add(this); }
    public int Interval { get; set { field = value; if (_timer is not null) _timer.Interval = TimeSpan.FromMilliseconds(Math.Max(1, value)); } } = 100;
    public object? Tag { get; set; }
    public bool Enabled
    {
        get => _timer?.IsEnabled ?? false;
        set
        {
            if (value)
            {
                _timer ??= new DispatcherTimer(TimeSpan.FromMilliseconds(Math.Max(1, Interval)), DispatcherPriority.Normal, (_, _) => OnTick(EventArgs.Empty));
                _timer.Interval = TimeSpan.FromMilliseconds(Math.Max(1, Interval));
                _timer.Start();
            }
            else _timer?.Stop();
        }
    }
    public void Start() => Enabled = true;
    public void Stop() => Enabled = false;
    protected virtual void OnTick(EventArgs e) => Tick?.Invoke(this, e);
    public event EventHandler? Tick;
    protected override void Dispose(bool disposing) { _timer?.Stop(); base.Dispose(disposing); }
}

public class ToolTip : Component, IExtenderProvider
{
    private readonly Dictionary<Control, string> _tips = [];
    public ToolTip() { }
    public ToolTip(IContainer cont) : this() { cont.Add(this); }
    public bool Active
    {
        get;
        set
        {
            if (field == value) return;
            field = value;
            foreach ((Control c, string t) in _tips) Apply(c, value ? t : null);
        }
    } = true;
    public int AutomaticDelay { get; set; } = 500;
    public int AutoPopDelay { get; set; } = 5000;
    public int InitialDelay { get; set; } = 500;
    public int ReshowDelay { get; set; } = 100;
    public bool ShowAlways { get; set; }
    public bool IsBalloon { get; set; }
    public bool UseAnimation { get; set; } = true;
    public bool UseFading { get; set; } = true;
    public bool OwnerDraw { get; set; }
    public string ToolTipTitle { get; set; } = "";
    public ToolTipIcon ToolTipIcon { get; set; }
    public Color BackColor { get; set; }
    public Color ForeColor { get; set; }
    public object? Tag { get; set; }
    public bool CanExtend(object target) => target is Control;
    public string? GetToolTip(Control? control) => control is not null && _tips.TryGetValue(control, out string? t) ? t : null;
    private readonly HashSet<Control> _wired = [];

    public void SetToolTip(Control control, string? caption)
    {
        if (string.IsNullOrEmpty(caption)) _tips.Remove(control); else _tips[control] = caption;
        Apply(control, Active ? caption : null);
    }

    private void Apply(Control control, string? caption)
    {
        AC.Control native = control.Native;
        if (_wired.Add(control))
        {
            native.AddHandler(AC.ToolTip.ToolTipOpeningEvent, (_, e) =>
            {
                PopupEventArgs pe = new(control.FindForm(), control, IsBalloon, Size.Empty);
                Popup?.Invoke(this, pe);
                if (pe.Cancel) e.Cancel = true;
            });
            AC.ToolTip.SetShowDelay(native, InitialDelay);
            AC.ToolTip.SetVerticalOffset(native, 22); // WinForms shows tips below the cursor, never under it
        }
        // An empty string would still open an (empty) Avalonia tooltip: only non-empty captions are tips.
        AC.ToolTip.SetTip(native, string.IsNullOrEmpty(caption) ? null : caption);
    }
    public void Show(string? text, IWin32Window window) { }
    public void Show(string? text, IWin32Window window, int duration) { }
    public void Show(string? text, IWin32Window window, Point point) { }
    public void Show(string? text, IWin32Window window, Point point, int duration) { }
    public void Show(string? text, IWin32Window window, int x, int y) { }
    public void Show(string? text, IWin32Window window, int x, int y, int duration) { }
    public void Hide(IWin32Window win) { }
    public void RemoveAll() => _tips.Clear();
    public event PopupEventHandler? Popup;
    public event DrawToolTipEventHandler? Draw;
}

public class PopupEventArgs : CancelEventArgs
{
    public PopupEventArgs(IWin32Window? associatedWindow, Control? associatedControl, bool isBalloon, Size size) { AssociatedControl = associatedControl; ToolTipSize = size; }
    public Control? AssociatedControl { get; }
    public Size ToolTipSize { get; set; }
}
public delegate void PopupEventHandler(object? sender, PopupEventArgs e);
public class DrawToolTipEventArgs : EventArgs { }
public delegate void DrawToolTipEventHandler(object? sender, DrawToolTipEventArgs e);
public interface IDeviceContext : IDisposable { IntPtr GetHdc(); void ReleaseHdc(); }
