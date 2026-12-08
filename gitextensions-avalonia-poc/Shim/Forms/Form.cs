using System.ComponentModel;
using Avalonia.Input;
using Avalonia.Threading;
using AC = Avalonia.Controls;

namespace System.Windows.Forms;

/// <summary>Top level window backed by an Avalonia <see cref="AC.Window"/>.</summary>
public class Form : ContainerControl
{
    private AC.Window? _window;
    private FormBorderStyle _formBorderStyle = FormBorderStyle.Sizable;
    private DialogResult _dialogResult;
    private bool _isModal;
    private bool _loaded;
    private bool _closing;
    private Form? _owner;
    private readonly List<Form> _ownedForms = [];
    private Icon? _icon;
    private FormWindowState _windowState;
    private CancellationTokenSource? _modalLoop;

    public Form()
    {
        _visible = false;
    }

    protected override Size DefaultSize => new(300, 300);
    internal override Size NonClientSize => _formBorderStyle == FormBorderStyle.None ? Size.Empty : new Size(16, 39);
    internal override bool IsTopLevelShown => _visible;

    /// <summary>The Avalonia window, created when the form is first shown.</summary>
    internal AC.Window? Window => _window;

    public IButtonControl? AcceptButton { get; set; }
    public IButtonControl? CancelButton { get; set; }
    public FormBorderStyle FormBorderStyle { get => _formBorderStyle; set { _formBorderStyle = value; ApplyWindowProps(); } }
    public FormStartPosition StartPosition { get; set; } = FormStartPosition.WindowsDefaultLocation;
    public bool MinimizeBox { get; set; } = true;
    public bool MaximizeBox { get; set; } = true;
    public bool ControlBox { get; set; } = true;
    public bool HelpButton { get; set; }
    public bool ShowIcon { get; set; } = true;
    public bool ShowInTaskbar { get; set; } = true;
    public bool TopMost { get; set; }
    protected virtual bool ShowWithoutActivation => false;
    public bool KeyPreview { get; set; }
    public bool IsMdiContainer { get; set; }
    public bool IsMdiChild => false;
    public bool RightToLeftLayout { get; set; }
    public double Opacity { get; set; } = 1.0;
    public Color TransparencyKey { get; set; }
    public SizeGripStyle SizeGripStyle { get; set; }
    public MenuStrip? MainMenuStrip { get; set; }
    public Icon? Icon { get => _icon; set => _icon = value; }
    public bool Modal => _isModal;
    public Form[] OwnedForms => [.. _ownedForms];
    public Form? MdiParent { get; set; }
    public Form[] MdiChildren => [];
    public Form? ActiveMdiChild => null;
    public static Form? ActiveForm { get; private set; }
    public Rectangle RestoreBounds => Bounds;
    public Point DesktopLocation { get => Location; set => Location = value; }
    public Rectangle DesktopBounds { get => Bounds; set => Bounds = value; }
    public bool AllowTransparency { get; set; }
    public new AutoSizeMode AutoSizeMode { get => AutoSizeModeInternal; set => SetAutoSizeMode(value); }
    public FormCornerPreference FormCornerPreference { get; set; }
    public Color FormBorderColor { get; set; }
    public Color FormCaptionBackColor { get; set; }
    public Color FormCaptionTextColor { get; set; }

    public Form? Owner
    {
        get => _owner;
        set { _owner?._ownedForms.Remove(this); _owner = value; value?._ownedForms.Add(this); }
    }

    public FormWindowState WindowState
    {
        get => _windowState;
        set
        {
            _windowState = value;
            if (_window is not null) _window.WindowState = ToAvalonia(value);
        }
    }

    public DialogResult DialogResult
    {
        get => _dialogResult;
        set
        {
            _dialogResult = value;
            if (_isModal && value != DialogResult.None) Close();
        }
    }

    public override string Text
    {
        get => base.Text;
        set { base.Text = value; if (_window is not null) _window.Title = value; }
    }

    // ------------------------------------------------------------------ showing
    protected override void SetVisibleCore(bool value)
    {
        if (value && _window is null) EnsureWindow(null);
        if (value == _visible) return;
        _visible = value;
        if (value)
        {
            CreateControl();
            if (!_loaded) { _loaded = true; OnLoad(EventArgs.Empty); }
            PerformLayout();
            if (!_isModal) _window!.Show();
            OnVisibleChanged(EventArgs.Empty);
            Dispatcher.UIThread.Post(() => OnShown(EventArgs.Empty));
        }
        else
        {
            _window?.Hide();
            OnVisibleChanged(EventArgs.Empty);
        }
    }

    public void Show(IWin32Window? owner)
    {
        if (owner is Form f) Owner = f;
        Show();
    }

    public DialogResult ShowDialog() => ShowDialog(null);

    public DialogResult ShowDialog(IWin32Window? owner)
    {
        if (owner is Control oc && oc.FindForm() is Form f) Owner = f;
        _dialogResult = DialogResult.None;
        _isModal = true;
        EnsureWindow(_owner);
        Visible = true;

        _modalLoop = new CancellationTokenSource();
        AC.Window? ownerWindow = _owner?._window;
        if (ownerWindow is not null) _ = _window!.ShowDialog(ownerWindow);
        else _window!.Show();
        Application.RunLoop(_modalLoop.Token);
        _isModal = false;
        return _dialogResult == DialogResult.None ? DialogResult.Cancel : _dialogResult;
    }

    public Task<DialogResult> ShowDialogAsync() => Task.FromResult(ShowDialog());
    public Task<DialogResult> ShowDialogAsync(IWin32Window owner) => Task.FromResult(ShowDialog(owner));

    private void EnsureWindow(Form? owner)
    {
        if (_window is not null) return;
        _window = new AC.Window
        {
            Content = Native,
            Title = Text,
            ShowActivated = true,
            SizeToContent = AC.SizeToContent.Manual,
        };
        Native.IsVisible = true; // the top-level visibility is controlled by the Avalonia window itself
        AC.Window window = _window;
        window.Opened += (_, _) => ShimAutomation.OnShown(this, window);
        if (Environment.GetEnvironmentVariable("GE_SHIM_TRACE_INPUT") == "1")
        {
            window.AddHandler(Avalonia.Input.InputElement.PointerPressedEvent, (_, e) => Console.Error.WriteLine($"[shim-input] window {Name} tunnel pressed src={(e.Source as Avalonia.Visual)?.GetType().Name} at {e.GetPosition(window)}"), Avalonia.Interactivity.RoutingStrategies.Tunnel, true);
            window.AddHandler(Avalonia.Input.InputElement.PointerWheelChangedEvent, (_, e) => Console.Error.WriteLine($"[shim-input] window {Name} wheel src={(e.Source as Avalonia.Visual)?.GetType().Name}"), Avalonia.Interactivity.RoutingStrategies.Tunnel, true);
        }
        ApplyWindowProps();
        _window.Width = ClientSize.Width;
        _window.Height = ClientSize.Height;
        _window.WindowStartupLocation = StartPosition switch
        {
            FormStartPosition.CenterParent when owner is not null => AC.WindowStartupLocation.CenterOwner,
            FormStartPosition.CenterParent or FormStartPosition.CenterScreen => AC.WindowStartupLocation.CenterScreen,
            _ => AC.WindowStartupLocation.Manual,
        };
        if (StartPosition == FormStartPosition.Manual) _window.Position = new Avalonia.PixelPoint(Left, Top);
        _window.WindowState = ToAvalonia(_windowState);

        _window.Resized += (_, e) =>
        {
            Size client = new((int)Math.Round(e.ClientSize.Width), (int)Math.Round(e.ClientSize.Height));
            if (client != ClientSize) base.SetClientSizeCore(client.Width, client.Height);
        };
        _window.PositionChanged += (_, e) => UpdateBounds(e.Point.X, e.Point.Y, Width, Height);
        _window.Activated += (_, _) => { ActiveForm = this; OnActivated(EventArgs.Empty); };
        _window.Deactivated += (_, _) => OnDeactivate(EventArgs.Empty);
        _window.Closing += (_, e) =>
        {
            if (_closing) return;
            FormClosingEventArgs args = new(CloseReason.UserClosing, false);
            OnFormClosing(args);
            e.Cancel = args.Cancel;
        };
        _window.Closed += (_, _) =>
        {
            _closing = true;
            OnFormClosed(new FormClosedEventArgs(CloseReason.UserClosing));
            _modalLoop?.Cancel();
            _visible = false;
            if (!_isModal) Dispose();
        };
        // WinForms key routing: ProcessCmdKey (shortcuts) and ProcessDialogKey (Enter/Escape => Accept/Cancel buttons).
        _window.AddHandler(InputElement.KeyDownEvent, (_, e) =>
        {
            Keys keyData = InputState.ToKeys(e.Key) | InputState.ToModifiers(e.KeyModifiers);
            Control target = FocusedControl() ?? this;
            if (KeyPreview)
            {
                KeyEventArgs ka = new(keyData);
                OnKeyDown(ka);
                if (ka.Handled) { e.Handled = true; return; }
            }
            if (target.RaiseCmdKey(keyData)) { e.Handled = true; return; }
            if (!target.WantsKey(keyData) && target.RaiseDialogKey(keyData)) e.Handled = true;
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
    }

    private Control? FocusedControl()
    {
        IInputElement? focused = _window?.FocusManager?.GetFocusedElement();
        for (Avalonia.Visual? v = focused as Avalonia.Visual; v is not null; v = Avalonia.VisualTree.VisualExtensions.GetVisualParent(v))
        {
            if (v is ShimHost h) return h.Owner;
        }
        return null;
    }

    private void ApplyWindowProps()
    {
        if (_window is null) return;
        _window.CanResize = _formBorderStyle is FormBorderStyle.Sizable or FormBorderStyle.SizableToolWindow;
        _window.WindowDecorations = _formBorderStyle == FormBorderStyle.None ? AC.WindowDecorations.None : AC.WindowDecorations.Full;
        _window.ShowInTaskbar = ShowInTaskbar;
        _window.Topmost = TopMost;
        if (MinimumSize.Width > 0) _window.MinWidth = Math.Max(0, MinimumSize.Width - NonClientSize.Width);
        if (MinimumSize.Height > 0) _window.MinHeight = Math.Max(0, MinimumSize.Height - NonClientSize.Height);
    }

    private static AC.WindowState ToAvalonia(FormWindowState s) => s switch
    {
        FormWindowState.Maximized => AC.WindowState.Maximized,
        FormWindowState.Minimized => AC.WindowState.Minimized,
        _ => AC.WindowState.Normal,
    };

    protected override void SetClientSizeCore(int x, int y)
    {
        base.SetClientSizeCore(x, y);
        if (_window is not null)
        {
            _window.Width = x;
            _window.Height = y;
        }
    }

    internal override void OnBoundsUpdated(Rectangle old)
    {
        if (_window is not null && old.Size != Size)
        {
            if (Math.Abs(_window.Width - ClientSize.Width) > 0.5) _window.Width = ClientSize.Width;
            if (Math.Abs(_window.Height - ClientSize.Height) > 0.5) _window.Height = ClientSize.Height;
        }
    }

    internal override void AfterLayout()
    {
        if (AutoSize)
        {
            Size pref = GetPreferredSize(Size.Empty);
            Size client = ClientSize;
            Size target = AutoSizeModeInternal == AutoSizeMode.GrowAndShrink ? pref : new Size(Math.Max(client.Width, pref.Width), Math.Max(client.Height, pref.Height));
            if (target != client) ClientSize = target;
        }
    }

    public void Close()
    {
        if (_window is null) { _visible = false; return; }
        FormClosingEventArgs args = new(CloseReason.UserClosing, false);
        OnFormClosing(args);
        if (args.Cancel) return;
        _closing = true;
        _window.Close();
    }

    public void Activate() => _window?.Activate();
    public void CenterToScreen() { }
    public void CenterToParent() { }
    public void LayoutMdi(MdiLayout value) { }
    public void AddOwnedForm(Form? ownedForm) { if (ownedForm is not null) ownedForm.Owner = this; }
    public void RemoveOwnedForm(Form? ownedForm) { if (ownedForm is not null) ownedForm.Owner = null; }
    public void SetDesktopLocation(int x, int y) => Location = new Point(x, y);
    public void SetDesktopBounds(int x, int y, int width, int height) => Bounds = new Rectangle(x, y, width, height);

    protected override bool ProcessDialogKey(Keys keyData)
    {
        if ((keyData & (Keys.Alt | Keys.Control)) == 0)
        {
            Keys key = keyData & Keys.KeyCode;
            if (key == Keys.Enter && AcceptButton is { } accept) { accept.PerformClick(); return true; }
            if (key == Keys.Escape && CancelButton is { } cancel) { cancel.PerformClick(); return true; }
        }
        return base.ProcessDialogKey(keyData);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && _window is not null && !_closing)
        {
            _closing = true;
            _window.Close();
        }
        base.Dispose(disposing);
    }

    protected virtual void OnLoad(EventArgs e) => Load?.Invoke(this, e);
    protected virtual void OnShown(EventArgs e) => Shown?.Invoke(this, e);
    protected virtual void OnFormClosing(FormClosingEventArgs e) => FormClosing?.Invoke(this, e);
    protected virtual void OnFormClosed(FormClosedEventArgs e) => FormClosed?.Invoke(this, e);
    protected virtual void OnActivated(EventArgs e) => Activated?.Invoke(this, e);
    protected virtual void OnDeactivate(EventArgs e) => Deactivate?.Invoke(this, e);
    protected virtual void OnResizeBegin(EventArgs e) => ResizeBegin?.Invoke(this, e);
    protected virtual void OnResizeEnd(EventArgs e) => ResizeEnd?.Invoke(this, e);
    protected virtual void OnClosing(CancelEventArgs e) { }
    protected virtual void OnClosed(EventArgs e) { }
    protected virtual void OnHelpButtonClicked(CancelEventArgs e) { }

    public event EventHandler? Load;
    public event EventHandler? Shown;
    public event FormClosingEventHandler? FormClosing;
    public event FormClosedEventHandler? FormClosed;
    public event EventHandler? Activated;
    public event EventHandler? Deactivate;
    public event EventHandler? ResizeBegin;
    public event EventHandler? ResizeEnd;
    public event CancelEventHandler? HelpButtonClicked;
}

public partial class Control
{
    /// <summary>Keys the control consumes itself (so they are not treated as dialog keys).</summary>
    internal virtual bool WantsKey(Keys keyData) => IsInputKey(keyData);
}
