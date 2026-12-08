namespace System.Windows.Forms;

public partial class Control
{
    protected virtual void OnTextChanged(EventArgs e) { UpdateNativeText(); NotifyAutoSize(nameof(Text)); TextChanged?.Invoke(this, e); }
    protected virtual void OnFontChanged(EventArgs e)
    {
        UpdateNativeAppearance();
        if (_controls is not null) foreach (Control c in _controls) c.OnParentFontChanged(e);
        NotifyAutoSize(nameof(Font));
        FontChanged?.Invoke(this, e);
    }
    protected virtual void OnParentFontChanged(EventArgs e) { if (_font is null) OnFontChanged(e); }
    protected virtual void OnForeColorChanged(EventArgs e) { UpdateNativeAppearance(); if (_controls is not null) foreach (Control c in _controls) c.OnParentForeColorChanged(e); ForeColorChanged?.Invoke(this, e); }
    protected virtual void OnParentForeColorChanged(EventArgs e) { if (_foreColor.IsEmpty) OnForeColorChanged(e); }
    protected virtual void OnBackColorChanged(EventArgs e) { UpdateNativeAppearance(); if (_controls is not null) foreach (Control c in _controls) c.OnParentBackColorChanged(e); BackColorChanged?.Invoke(this, e); }
    protected virtual void OnParentBackColorChanged(EventArgs e) { if (_backColor.IsEmpty) OnBackColorChanged(e); }
    protected virtual void OnParentChanged(EventArgs e) => ParentChanged?.Invoke(this, e);
    protected virtual void OnParentVisibleChanged(EventArgs e) => OnVisibleChanged(e);
    protected virtual void OnParentEnabledChanged(EventArgs e) => OnEnabledChanged(e);
    protected virtual void OnVisibleChanged(EventArgs e) { VisibleChanged?.Invoke(this, e); }
    protected virtual void OnEnabledChanged(EventArgs e) { EnabledChanged?.Invoke(this, e); }
    protected virtual void OnHandleCreated(EventArgs e) => HandleCreated?.Invoke(this, e);
    protected virtual void OnHandleDestroyed(EventArgs e) => HandleDestroyed?.Invoke(this, e);
    protected virtual void OnClick(EventArgs e) => Click?.Invoke(this, e);
    protected virtual void OnDoubleClick(EventArgs e) => DoubleClick?.Invoke(this, e);
    protected void ResetMouseEventArgs() { }
    protected virtual void OnMouseClick(MouseEventArgs e) => MouseClick?.Invoke(this, e);
    protected virtual void OnMouseDoubleClick(MouseEventArgs e) => MouseDoubleClick?.Invoke(this, e);
    protected virtual void OnMouseDown(MouseEventArgs e) => MouseDown?.Invoke(this, e);
    protected virtual void OnMouseUp(MouseEventArgs e) => MouseUp?.Invoke(this, e);
    protected virtual void OnMouseMove(MouseEventArgs e) => MouseMove?.Invoke(this, e);
    protected virtual void OnMouseWheel(MouseEventArgs e) => MouseWheel?.Invoke(this, e);
    protected virtual void OnMouseEnter(EventArgs e) => MouseEnter?.Invoke(this, e);
    protected virtual void OnMouseLeave(EventArgs e) => MouseLeave?.Invoke(this, e);
    protected virtual void OnMouseHover(EventArgs e) => MouseHover?.Invoke(this, e);
    protected virtual void OnMouseCaptureChanged(EventArgs e) => MouseCaptureChanged?.Invoke(this, e);
    protected virtual void OnKeyDown(KeyEventArgs e) => KeyDown?.Invoke(this, e);
    protected virtual void OnKeyUp(KeyEventArgs e) => KeyUp?.Invoke(this, e);
    protected virtual void OnKeyPress(KeyPressEventArgs e) => KeyPress?.Invoke(this, e);
    protected virtual void OnPreviewKeyDown(PreviewKeyDownEventArgs e) => PreviewKeyDown?.Invoke(this, e);
    protected virtual void OnGotFocus(EventArgs e) => GotFocus?.Invoke(this, e);
    protected virtual void OnLostFocus(EventArgs e) => LostFocus?.Invoke(this, e);
    protected virtual void OnEnter(EventArgs e) => Enter?.Invoke(this, e);
    protected virtual void OnLeave(EventArgs e) => Leave?.Invoke(this, e);
    protected virtual void OnValidating(System.ComponentModel.CancelEventArgs e) => Validating?.Invoke(this, e);
    protected virtual void OnValidated(EventArgs e) => Validated?.Invoke(this, e);
    protected virtual void OnControlAdded(ControlEventArgs e) => ControlAdded?.Invoke(this, e);
    protected virtual void OnControlRemoved(ControlEventArgs e) => ControlRemoved?.Invoke(this, e);
    protected virtual void OnDragDrop(DragEventArgs drgevent) => DragDrop?.Invoke(this, drgevent);
    protected virtual void OnDragEnter(DragEventArgs drgevent) => DragEnter?.Invoke(this, drgevent);
    protected virtual void OnDragOver(DragEventArgs drgevent) => DragOver?.Invoke(this, drgevent);
    protected virtual void OnDragLeave(EventArgs e) => DragLeave?.Invoke(this, e);
    protected virtual void OnGiveFeedback(GiveFeedbackEventArgs gfbevent) => GiveFeedback?.Invoke(this, gfbevent);
    protected virtual void OnQueryContinueDrag(QueryContinueDragEventArgs qcdevent) => QueryContinueDrag?.Invoke(this, qcdevent);
    protected virtual void OnContextMenuStripChanged(EventArgs e) => ContextMenuStripChanged?.Invoke(this, e);
    protected virtual void OnHelpRequested(HelpEventArgs hevent) => HelpRequested?.Invoke(this, hevent);
    protected virtual void OnDpiChangedAfterParent(EventArgs e) => DpiChangedAfterParent?.Invoke(this, e);
    protected virtual void OnDpiChangedBeforeParent(EventArgs e) => DpiChangedBeforeParent?.Invoke(this, e);
    protected virtual void OnSystemColorsChanged(EventArgs e) => SystemColorsChanged?.Invoke(this, e);
    protected virtual void OnRightToLeftChanged(EventArgs e) => RightToLeftChanged?.Invoke(this, e);
    protected virtual void OnInvalidated(InvalidateEventArgs e) => Invalidated?.Invoke(this, e);
    protected virtual void OnStyleChanged(EventArgs e) { }
    protected virtual void OnTabStopChanged(EventArgs e) { }
    protected virtual void OnCursorChanged(EventArgs e) => CursorChanged?.Invoke(this, e);
    protected virtual void OnBindingContextChanged(EventArgs e) { }
    protected virtual void OnImeModeChanged(EventArgs e) { }
    protected virtual void InitLayout() { }

    internal void RaiseClick() => OnClick(EventArgs.Empty);
    internal void RaiseControlAdded(Control c) => OnControlAdded(new ControlEventArgs(c));
    internal void RaiseControlRemoved(Control c) => OnControlRemoved(new ControlEventArgs(c));
    internal void RaiseInitLayout() => InitLayout();

    /// <summary>Auto-sized controls re-layout their parent when content affecting their size changes.</summary>
    internal void NotifyAutoSize(string property)
    {
        if (_autoSize)
        {
            _parent?.ChildLayoutChanged(this, property);
        }
    }

    public event EventHandler? TextChanged;
    public event EventHandler? FontChanged;
    public event EventHandler? ForeColorChanged;
    public event EventHandler? BackColorChanged;
    public event EventHandler? BackgroundImageChanged;
    public event EventHandler? ParentChanged;
    public event EventHandler? VisibleChanged;
    public event EventHandler? EnabledChanged;
    public event EventHandler? HandleCreated;
    public event EventHandler? HandleDestroyed;
    public event EventHandler? Click;
    public event EventHandler? DoubleClick;
    public event MouseEventHandler? MouseClick;
    public event MouseEventHandler? MouseDoubleClick;
    public event MouseEventHandler? MouseDown;
    public event MouseEventHandler? MouseUp;
    public event MouseEventHandler? MouseMove;
    public event MouseEventHandler? MouseWheel;
    public event EventHandler? MouseEnter;
    public event EventHandler? MouseLeave;
    public event EventHandler? MouseHover;
    public event EventHandler? MouseCaptureChanged;
    public event KeyEventHandler? KeyDown;
    public event KeyEventHandler? KeyUp;
    public event KeyPressEventHandler? KeyPress;
    public event PreviewKeyDownEventHandler? PreviewKeyDown;
    public event EventHandler? GotFocus;
    public event EventHandler? LostFocus;
    public event EventHandler? Enter;
    public event EventHandler? Leave;
    public event System.ComponentModel.CancelEventHandler? Validating;
    public event EventHandler? Validated;
    public event ControlEventHandler? ControlAdded;
    public event ControlEventHandler? ControlRemoved;
    public event DragEventHandler? DragDrop;
    public event DragEventHandler? DragEnter;
    public event DragEventHandler? DragOver;
    public event EventHandler? DragLeave;
    public event GiveFeedbackEventHandler? GiveFeedback;
    public event QueryContinueDragEventHandler? QueryContinueDrag;
    public event PaintEventHandler? Paint;
    public event EventHandler? ContextMenuStripChanged;
    public event HelpEventHandler? HelpRequested;
    public event EventHandler? DpiChangedAfterParent;
    public event EventHandler? DpiChangedBeforeParent;
    public event EventHandler? SystemColorsChanged;
    public event EventHandler? RightToLeftChanged;
    public event EventHandler? TabIndexChanged;
    public event EventHandler? CursorChanged;
    public event InvalidateEventHandler? Invalidated;
    public event EventHandler? StyleChanged;
    public event EventHandler? TabStopChanged;
    public event EventHandler? ImeModeChanged;
    public event EventHandler? BindingContextChanged;
    public event EventHandler? ChangeUICues;
    public event EventHandler? RegionChanged;
}

