using System.Collections;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Forms.Layout;
using Avalonia.Threading;
using AC = Avalonia.Controls;

namespace System.Windows.Forms;

/// <summary>
///  WinForms Control implemented on Avalonia. Geometry and layout follow WinForms semantics (computed by the
///  shim's own layout engines); Avalonia is used for rendering, text, input and native-looking controls.
/// </summary>
[DefaultEvent("Click")]
public partial class Control : Component, IWin32Window, ISynchronizeInvoke, IComponent, IDisposable
{
    private static int s_nextHandle = 0x1000;

    private Rectangle _bounds;
    private Control? _parent;
    private ControlCollection? _controls;
    private string _text = "";
    private string _name = "";
    private Font? _font;
    private Color _foreColor = Color.Empty;
    private Color _backColor = Color.Empty;
    internal bool _visible = true;
    private bool _enabled = true;
    private DockStyle _dock;
    private AnchorStyles _anchor = AnchorStyles.Top | AnchorStyles.Left;
    private Padding? _margin;
    private Padding? _padding;
    private bool _autoSize;
    private Size _minimumSize;
    private Size _maximumSize;
    private int _layoutSuspendCount;
    private bool _layoutPending;
    private bool _inLayout;
    private IntPtr _handle;
    private ControlStyles _styles = ControlStyles.UserPaint | ControlStyles.StandardClick | ControlStyles.Selectable | ControlStyles.StandardDoubleClick | ControlStyles.AllPaintingInWmPaint | ControlStyles.UseTextForAccessibility;
    private Cursor? _cursor;
    private ContextMenuStrip? _contextMenuStrip;
    private RightToLeft _rightToLeft = RightToLeft.Inherit;
    internal AnchorInfo? _anchorInfo;
    internal bool _isDisposed;

    public Control()
    {
        _bounds = new Rectangle(Point.Empty, DefaultSize);
        _minimumSize = DefaultMinimumSize;
        _maximumSize = DefaultMaximumSize;
    }

    public Control(string? text) : this() { Text = text; }
    public Control(Control? parent, string? text) : this(text) { parent?.Controls.Add(this); }
    public Control(string? text, int left, int top, int width, int height) : this(text) { Bounds = new Rectangle(left, top, width, height); }
    public Control(Control? parent, string? text, int left, int top, int width, int height) : this(text, left, top, width, height) { parent?.Controls.Add(this); }

    // ------------------------------------------------------------------ defaults
    protected virtual Size DefaultSize => Size.Empty;
    protected virtual Padding DefaultMargin => new(3);
    protected virtual Padding DefaultPadding => Padding.Empty;
    protected virtual Size DefaultMinimumSize => Size.Empty;
    protected virtual Size DefaultMaximumSize => Size.Empty;
    protected virtual Cursor DefaultCursor => Cursors.Default;
    protected virtual ImeMode DefaultImeMode => ImeMode.Inherit;
    public static Font DefaultFont => SystemFonts.DefaultFont;
    public static Color DefaultForeColor => SystemColors.ControlText;
    public static Color DefaultBackColor => SystemColors.Control;
    public static Keys ModifierKeys => InputState.Modifiers;
    public static MouseButtons MouseButtons => InputState.Buttons;
    public static Point MousePosition => InputState.ScreenPosition;
    public static bool CheckForIllegalCrossThreadCalls { get; set; }

    // ------------------------------------------------------------------ identity / misc
    public string Name { get => _name; set => _name = value ?? ""; }
    public object? Tag { get; set; }
    public string? AccessibleName { get; set; }
    public string? AccessibleDescription { get; set; }
    public AccessibleRole AccessibleRole { get; set; }
    public AccessibleObject AccessibilityObject => new(this);
    public string? AccessibleDefaultActionDescription { get; set; }
    public ImeMode ImeMode { get; set; }
    public bool CausesValidation { get; set; } = true;
    public bool AllowDrop { get; set; }
    public int TabIndex { get; set { field = value; TabIndexChanged?.Invoke(this, EventArgs.Empty); } }
    public bool TabStop { get; set; } = true;
    public bool UseWaitCursor { get; set; }
    public virtual RightToLeft RightToLeft { get => _rightToLeft == RightToLeft.Inherit ? (_parent?.RightToLeft ?? RightToLeft.No) : _rightToLeft; set => _rightToLeft = value; }
    public bool IsMirrored => false;
    public virtual bool Focused => NativeHasFocus();
    public bool ContainsFocus => Focused || (_controls?.Cast<Control>().Any(c => c.ContainsFocus) ?? false);
    public bool CanFocus => Visible && Enabled && GetStyle(ControlStyles.Selectable);
    public bool CanSelect => CanFocus;
    public virtual bool AutoScroll { get; set; }
    public bool Capture { get; set; }
    public bool IsDisposed => _isDisposed;
    public bool Disposing { get; private set; }
    public bool RecreatingHandle => false;
    public bool InvokeRequired => !Dispatcher.UIThread.CheckAccess();
    public bool IsAccessible { get; set; }
    public new ISite? Site { get => base.Site; set => base.Site = value; }
    public virtual ContextMenuStrip? ContextMenuStrip { get => _contextMenuStrip; set { _contextMenuStrip = value; OnContextMenuStripChanged(EventArgs.Empty); } }
    public virtual Cursor Cursor { get => _cursor ?? _parent?.Cursor ?? DefaultCursor; set { _cursor = value; ApplyCursor(); } }
    public virtual Image? BackgroundImage { get; set; }
    public virtual ImageLayout BackgroundImageLayout { get; set; }
    public ControlBindingsCollection DataBindings { get; } = new();
    public BindingContext? BindingContext { get; set; }
    public int DeviceDpi => 96;
    public Region? Region { get; set; }
    public Control? TopLevelControl { get { Control c = this; while (c._parent is not null) c = c._parent; return c is Form ? c : null; } }
    public Form? FindForm() { Control? c = this; while (c is not null and not Form) c = c._parent; return c as Form; }
    public IContainerControl? GetContainerControl() { Control? c = _parent; while (c is not null && c is not IContainerControl) c = c._parent; return c as IContainerControl; }
    public virtual Control? GetChildAtPoint(Point pt) => _controls?.Cast<Control>().FirstOrDefault(c => c.Visible && c.Bounds.Contains(pt));
    public Control? GetChildAtPoint(Point pt, GetChildAtPointSkip skip) => GetChildAtPoint(pt);
    public bool IsAncestorSiteInDesignMode => false;
    protected bool DesignMode => false;
    protected internal virtual bool ShowFocusCues => true;
    protected internal virtual bool ShowKeyboardCues => true;
    protected virtual bool CanRaiseEvents => true;
    protected virtual bool DoubleBuffered { get; set; }
    protected bool ResizeRedraw { get; set; }
    protected virtual CreateParams CreateParams => new() { ClassName = GetType().Name };
    protected virtual bool ScaleChildren => true;
    protected virtual void ScaleControl(SizeF factor, BoundsSpecified specified) { }
    public void Scale(SizeF factor) { }
    protected virtual Rectangle GetScaledBounds(Rectangle bounds, SizeF factor, BoundsSpecified specified) => bounds;

    // ------------------------------------------------------------------ text / appearance
    [AllowNull]
    public virtual string Text
    {
        get => _text;
        set
        {
            value ??= "";
            if (_text == value) return;
            _text = value;
            OnTextChanged(EventArgs.Empty);
        }
    }

    [AllowNull]
    public virtual Font Font
    {
        get => _font ?? _parent?.Font ?? DefaultFont;
        set
        {
            if (Equals(_font, value)) return;
            _font = value;
            OnFontChanged(EventArgs.Empty);
        }
    }

    public int FontHeight { get => Font.Height; set { } }

    public virtual Color ForeColor
    {
        get => !_foreColor.IsEmpty ? _foreColor : _parent?.ForeColor ?? DefaultForeColor;
        set { if (_foreColor == value) return; _foreColor = value; OnForeColorChanged(EventArgs.Empty); }
    }

    public virtual Color BackColor
    {
        get => !_backColor.IsEmpty ? _backColor : _parent?.BackColor ?? DefaultBackColor;
        set { if (_backColor == value) return; _backColor = value; OnBackColorChanged(EventArgs.Empty); }
    }

    internal bool HasOwnBackColor => !_backColor.IsEmpty;
    public void ResetBackColor() => BackColor = Color.Empty;
    public void ResetForeColor() => ForeColor = Color.Empty;
    public void ResetFont() => Font = null;
    public void ResetText() => Text = "";
    public void ResetCursor() => _cursor = null;
    public virtual void ResetRightToLeft() => _rightToLeft = RightToLeft.Inherit;

    // ------------------------------------------------------------------ visibility / enablement
    public bool Visible
    {
        get => _visible && (_parent?.Visible ?? IsTopLevelShown);
        set => SetVisibleCore(value);
    }

    internal virtual bool IsTopLevelShown => true;
    internal bool VisibleSelf => _visible;

    protected virtual void SetVisibleCore(bool value)
    {
        if (_visible == value) return;
        _visible = value;
        if (_native is not null) _native.IsVisible = value;
        if (value) CreateControl();
        OnVisibleChanged(EventArgs.Empty);
        _parent?.PerformLayout(this, nameof(Visible));
    }

    public bool Enabled
    {
        get => _enabled && (_parent?.Enabled ?? true);
        set
        {
            if (_enabled == value) return;
            _enabled = value;
            if (_native is not null) _native.IsEnabled = value;
            OnEnabledChanged(EventArgs.Empty);
        }
    }

    public void Show() => Visible = true;
    public void Hide() => Visible = false;

    // ------------------------------------------------------------------ handle emulation
    public IntPtr Handle { get { if (_handle == IntPtr.Zero) CreateHandle(); return _handle; } }
    public bool IsHandleCreated => _handle != IntPtr.Zero;
    public bool Created => IsHandleCreated;

    protected virtual void CreateHandle()
    {
        if (_handle != IntPtr.Zero) return;
        _handle = Interlocked.Increment(ref s_nextHandle);
        MessageBridge.Register(_handle, this);
        _ = Native;
        OnHandleCreated(EventArgs.Empty);
    }

    protected void RecreateHandle() { }

    /// <summary>Handles a Win32 message sent with SendMessage to this control's handle (see MessageBridge).</summary>
    internal virtual IntPtr OnBridgedMessage(int msg, IntPtr wParam, IntPtr lParam) => IntPtr.Zero;
    protected virtual void DestroyHandle()
    {
        if (_handle == IntPtr.Zero) return;
        OnHandleDestroyed(EventArgs.Empty);
        MessageBridge.Unregister(_handle);
        _handle = IntPtr.Zero;
    }

    public void CreateControl()
    {
        if (!_visible) return;
        bool created = IsHandleCreated;
        CreateHandle();
        if (_controls is not null)
        {
            foreach (Control c in _controls.Cast<Control>().ToArray()) c.CreateControl();
        }
        if (!created) OnCreateControl();
    }

    protected virtual void OnCreateControl() { }
    public static Control? FromHandle(IntPtr handle) => null;
    public static Control? FromChildHandle(IntPtr handle) => null;

    // ------------------------------------------------------------------ hierarchy
    public Control? Parent
    {
        get => _parent;
        set
        {
            if (_parent == value) return;
            _parent?.Controls.Remove(this);
            value?.Controls.Add(this);
        }
    }

    internal void SetParentInternal(Control? parent)
    {
        _parent = parent;
        _anchorInfo = null;
        OnParentChanged(EventArgs.Empty);
        if (_font is null) OnParentFontChanged(EventArgs.Empty);
        if (_foreColor.IsEmpty) OnForeColorChanged(EventArgs.Empty);
        if (_backColor.IsEmpty) OnBackColorChanged(EventArgs.Empty);
        if (parent is not null && parent.IsHandleCreated && _visible) CreateControl();
    }

    public ControlCollection Controls => _controls ??= CreateControlsInstance();
    protected virtual ControlCollection CreateControlsInstance() => new(this);
    public bool HasChildren => _controls is { Count: > 0 };
    public bool Contains(Control? ctl) { while (ctl is not null) { ctl = ctl._parent; if (ctl == this) return true; } return false; }
    public void BringToFront() { if (_parent is not null) _parent.Controls.SetChildIndex(this, 0); }
    public void SendToBack() { if (_parent is not null) _parent.Controls.SetChildIndex(this, _parent.Controls.Count - 1); }

    internal virtual void OnChildrenChanged()
    {
        if (_native is not null) SyncNativeChildren();
    }

    // ------------------------------------------------------------------ styles
    protected void SetStyle(ControlStyles flag, bool value) => _styles = value ? _styles | flag : _styles & ~flag;
    protected bool GetStyle(ControlStyles flag) => (_styles & flag) == flag;
    protected void UpdateStyles() { }
    protected void SetTopLevel(bool value) { }
    protected virtual void WndProc(ref Message m) => DefWndProc(ref m);
    protected void DefWndProc(ref Message m) { }
    public virtual bool PreProcessMessage(ref Message msg) => false;
    protected virtual bool ProcessCmdKey(ref Message msg, Keys keyData) => _parent?.ProcessCmdKey(ref msg, keyData) ?? false;
    protected virtual bool ProcessDialogKey(Keys keyData) => _parent?.ProcessDialogKey(keyData) ?? false;
    protected virtual bool ProcessDialogChar(char charCode) => false;
    protected virtual bool ProcessKeyPreview(ref Message m) => false;
    protected virtual bool ProcessMnemonic(char charCode) => false;
    protected virtual bool IsInputKey(Keys keyData) => false;
    protected virtual bool IsInputChar(char charCode) => true;
    public static bool IsMnemonic(char charCode, string? text) => text is not null && text.Contains("&" + char.ToString(charCode), StringComparison.OrdinalIgnoreCase);
    internal bool RaiseCmdKey(Keys keyData) { Message m = default; return ProcessCmdKey(ref m, keyData); }
    internal bool RaiseDialogKey(Keys keyData) => ProcessDialogKey(keyData);

    // ------------------------------------------------------------------ threading
    public object Invoke(Delegate method) => Invoke(method, null);
    public object Invoke(Delegate method, params object?[]? args)
        => Dispatcher.UIThread.CheckAccess() ? method.DynamicInvoke(args)! : Dispatcher.UIThread.Invoke(() => method.DynamicInvoke(args))!;
    public void Invoke(Action method) { if (Dispatcher.UIThread.CheckAccess()) method(); else Dispatcher.UIThread.Invoke(method); }
    public T Invoke<T>(Func<T> method) => Dispatcher.UIThread.CheckAccess() ? method() : Dispatcher.UIThread.Invoke(method);
    public IAsyncResult BeginInvoke(Delegate method) => BeginInvoke(method, null);
    public IAsyncResult BeginInvoke(Action method) => BeginInvoke((Delegate)method, null);
    public IAsyncResult BeginInvoke(Delegate method, params object?[]? args)
    {
        DispatcherOperation op = Dispatcher.UIThread.InvokeAsync(() => method.DynamicInvoke(args));
        return new DispatcherAsyncResult(op.GetTask());
    }
    public object? EndInvoke(IAsyncResult asyncResult) { ((DispatcherAsyncResult)asyncResult).Task.GetAwaiter().GetResult(); return null; }
    public Task InvokeAsync(Action callback, CancellationToken cancellationToken = default) => Dispatcher.UIThread.InvokeAsync(callback, DispatcherPriority.Normal, cancellationToken).GetTask();
    public Task<T> InvokeAsync<T>(Func<T> callback, CancellationToken cancellationToken = default) => Dispatcher.UIThread.InvokeAsync(callback, DispatcherPriority.Normal, cancellationToken).GetTask();

    private sealed class DispatcherAsyncResult(Task task) : IAsyncResult
    {
        public Task Task { get; } = task;
        public object? AsyncState => null;
        public WaitHandle AsyncWaitHandle => ((IAsyncResult)Task).AsyncWaitHandle;
        public bool CompletedSynchronously => false;
        public bool IsCompleted => Task.IsCompleted;
    }

    // ------------------------------------------------------------------ painting
    public void Invalidate()
    {
        if (_native is null) return;
        if (PaintLayer.InRender)
        {
            // OnPaint code may change state that invalidates (e.g. a column width); Avalonia forbids that during render.
            Avalonia.Threading.Dispatcher.UIThread.Post(Invalidate, Avalonia.Threading.DispatcherPriority.Render);
            return;
        }
        _native.Painter?.InvalidateVisual();
        _native.InvalidateVisual();
    }
    public void Invalidate(bool invalidateChildren) => Invalidate();
    public void Invalidate(Rectangle rc) => Invalidate();
    public void Invalidate(Rectangle rc, bool invalidateChildren) => Invalidate();
    public void Invalidate(Region? region) => Invalidate();
    public void Invalidate(Region? region, bool invalidateChildren) => Invalidate();
    public void Update() { }
    public virtual void Refresh() => Invalidate();
    public Graphics CreateGraphics() => Graphics.FromImage(new Bitmap(Math.Max(1, Width), Math.Max(1, Height)));
    public void DrawToBitmap(Bitmap bitmap, Rectangle targetBounds) { }
    protected virtual void OnPaint(PaintEventArgs e) => Paint?.Invoke(this, e);
    protected virtual void OnPaintBackground(PaintEventArgs pevent)
    {
        if (HasOwnBackColor || this is Form || this is UserControl)
        {
            pevent.Graphics.FillRectangle(new SolidBrush(BackColor), ClientRectangle);
        }
    }
    internal bool HasPaintHandlers => Paint is not null;
    internal void RaisePaint(PaintEventArgs e) { OnPaintBackground(e); OnPaint(e); }
    internal virtual bool PaintsItself => GetType().GetMethod(nameof(OnPaint), System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.DeclaringType != typeof(Control) || Paint is not null;

    // ------------------------------------------------------------------ focus
    public bool Focus() { _native?.Focus(); return Focused; }
    public void Select() => Focus();
    // Non-public WinForms members that GitExtensions invokes via reflection.
    internal void BeginUpdateInternal() { }
    internal bool EndUpdateInternal() => true;
    protected virtual void Select(bool directed, bool forward) => Focus();
    public bool SelectNextControl(Control? ctl, bool forward, bool tabStopOnly, bool nested, bool wrap) => false;
    public Control? GetNextControl(Control? ctl, bool forward) => null;

    // ------------------------------------------------------------------ dispose
    protected override void Dispose(bool disposing)
    {
        if (_isDisposed) return;
        Disposing = true;
        if (disposing)
        {
            if (_controls is not null)
            {
                foreach (Control c in _controls.Cast<Control>().ToArray()) c.Dispose();
            }
            _parent?.Controls.Remove(this);
            DestroyHandle();
        }
        _isDisposed = true;
        base.Dispose(disposing);
        Disposing = false;
    }

    // ------------------------------------------------------------------ misc api
    public DragDropEffects DoDragDrop(object data, DragDropEffects allowedEffects) => DragDropEffects.None;
    public DragDropEffects DoDragDrop(object data, DragDropEffects allowedEffects, Bitmap? dragImage, Point cursorOffset, bool useDefaultDragImage) => DragDropEffects.None;
    public void ResetImeMode() { }
    public void ResetBindings() { }
    protected void AccessibilityNotifyClients(AccessibleEvents accEvent, int childID) { }
    protected virtual AccessibleObject CreateAccessibilityInstance() => new(this);
    protected virtual void NotifyInvalidate(Rectangle invalidatedArea) { }
    protected void RaiseKeyEvent(object key, KeyEventArgs e) { }
    public void SetAutoSizeMode(AutoSizeMode mode) => _autoSizeMode = mode;
    protected AutoSizeMode GetAutoSizeMode() => _autoSizeMode;
    internal AutoSizeMode AutoSizeModeInternal => _autoSizeMode;
    private AutoSizeMode _autoSizeMode = AutoSizeMode.GrowOnly;
    public override string ToString() => $"{GetType().FullName}, Text: {Text}";
}
