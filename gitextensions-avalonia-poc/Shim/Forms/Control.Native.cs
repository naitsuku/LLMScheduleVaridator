using Avalonia;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using AC = Avalonia.Controls;
using AM = Avalonia.Media;
using AP = Avalonia.Controls.Primitives;

namespace System.Windows.Forms;

/// <summary>Bridge between a WinForms control and its Avalonia visual.</summary>
public partial class Control
{
    internal ShimHost? _native;
    private bool _mouseInside;
    private bool _leftPressed;

    /// <summary>The Avalonia visual representing this control (created on demand).</summary>
    internal ShimHost Native => _native ?? CreateNativeTree();
    internal ShimHost? NativeOrNull => _native;

    /// <summary>The native Avalonia control providing the look and behaviour (e.g. a Button). Null for plain containers.</summary>
    internal AC.Control? ContentNative { get; private set; }

    /// <summary>Creates the Avalonia control implementing this WinForms control, or null for containers/custom-drawn controls.</summary>
    internal virtual AC.Control? CreateContentNative() => null;

    /// <summary>Whether the generic pointer-up => Click emulation applies (false when the native control raises Click itself).</summary>
    internal virtual bool RaisesGenericClick => true;

    private ShimHost CreateNativeTree()
    {
        _native = new ShimHost(this) { IsVisible = _visible, IsEnabled = _enabled };
        _native.AttachPainter();
        ContentNative = CreateContentNative();
        if (ContentNative is not null)
        {
            _native.Children.Add(ContentNative);
        }
        WireInput(_native);
        UpdateNativeAppearance();
        UpdateNativeText();
        SyncNativeChildren();
        ApplyCursor();
        OnNativeCreated();
        return _native;
    }

    internal virtual void OnNativeCreated() { }

    /// <summary>Replaces the native content control (e.g. when a property change needs a different Avalonia control).</summary>
    internal void RecreateContentNative()
    {
        if (_native is null) return;
        if (ContentNative is not null) _native.Children.Remove(ContentNative);
        ContentNative = CreateContentNative();
        if (ContentNative is not null) _native.Children.Insert(Math.Min(1, _native.Children.Count), ContentNative);
        UpdateNativeAppearance();
        UpdateNativeText();
        InvalidateNativeArrange();
    }

    internal void SyncNativeChildren()
    {
        if (_native is null) return;
        var desired = new List<AC.Control> { _native.Painter };
        if (ContentNative is not null) desired.Add(ContentNative);
        if (_controls is not null)
        {
            // WinForms: Controls[0] is on top of the z-order => last Avalonia child.
            for (int i = _controls.Count - 1; i >= 0; i--) desired.Add(_controls[i].Native);
        }
        if (_native.Children.SequenceEqual(desired)) return;
        foreach (AC.Control c in desired) (c.Parent as AC.Panel)?.Children.Remove(c);
        _native.Children.Clear();
        _native.Children.AddRange(desired);
        InvalidateNativeArrange();
    }

    internal void InvalidateNativeArrange()
    {
        if (PaintLayer.InRender) { Avalonia.Threading.Dispatcher.UIThread.Post(InvalidateNativeArrange, Avalonia.Threading.DispatcherPriority.Render); return; }
        _native?.InvalidateMeasure();
        _native?.InvalidateArrange();
    }

    internal virtual void UpdateNativeText() { }

    internal virtual void UpdateNativeAppearance()
    {
        if (_native is null) return;
        if (ContentNative is AP.TemplatedControl t)
        {
            ApplyFont(t);
            t.Foreground = new AM.SolidColorBrush(ForeColor.ToAvalonia());
            if (HasOwnBackColor) t.Background = new AM.SolidColorBrush(BackColor.ToAvalonia());
        }
        else if (ContentNative is AC.TextBlock tb)
        {
            ApplyFont(tb);
            tb.Foreground = new AM.SolidColorBrush(ForeColor.ToAvalonia());
        }
        Invalidate();
    }

    internal void ApplyFont(AvaloniaObject o)
    {
        Font f = Font;
        o.SetValue(AP.TemplatedControl.FontFamilyProperty, f.FontFamily.AvaloniaFamily);
        o.SetValue(AP.TemplatedControl.FontSizeProperty, f.PixelSize);
        o.SetValue(AP.TemplatedControl.FontWeightProperty, f.Bold ? AM.FontWeight.Bold : AM.FontWeight.Normal);
        o.SetValue(AP.TemplatedControl.FontStyleProperty, f.Italic ? AM.FontStyle.Italic : AM.FontStyle.Normal);
    }

    private void ApplyCursor()
    {
        if (_native is not null && _cursor is not null) _native.Cursor = _cursor.ToAvalonia();
    }

    private bool NativeHasFocus() => _native?.IsKeyboardFocusWithin ?? false;

    /// <summary>True when the routed event originated in this control and not in a child control.</summary>
    internal bool IsOwnEvent(RoutedEventArgs e)
    {
        for (Visual? v = e.Source as Visual; v is not null; v = v.GetVisualParent())
        {
            if (v is ShimHost h) return h.Owner == this;
        }
        return false;
    }

    private static readonly bool s_traceInput = Environment.GetEnvironmentVariable("GE_SHIM_TRACE_INPUT") == "1";

    private void WireInput(ShimHost host)
    {
        host.AddHandler(InputElement.PointerPressedEvent, (_, e) =>
        {
            if (s_traceInput) Console.Error.WriteLine($"[shim-input] pressed host={GetType().Name}({Name}) own={IsOwnEvent(e)} src={(e.Source as Visual)?.GetType().Name} handled={e.Handled}");
            if (!IsOwnEvent(e)) return;
            PointerPoint p = e.GetCurrentPoint(host);
            InputState.Update(e.KeyModifiers, p.Properties);
            MouseEventArgs args = InputState.ToMouseArgs(p, e.ClickCount);
            if (args.Button == MouseButtons.Left) _leftPressed = true;
            OnMouseDown(args);
            if (e.ClickCount == 2 && RaisesGenericClick) { OnDoubleClick(EventArgs.Empty); OnMouseDoubleClick(args); }
        }, RoutingStrategies.Bubble, handledEventsToo: true);

        host.AddHandler(InputElement.PointerReleasedEvent, (_, e) =>
        {
            if (!IsOwnEvent(e)) return;
            PointerPoint p = e.GetCurrentPoint(host);
            MouseEventArgs args = InputState.ToMouseArgs(p, 1, e.InitialPressMouseButton);
            OnMouseUp(args);
            if (args.Button == MouseButtons.Right && _contextMenuStrip is not null)
            {
                _contextMenuStrip.Show(this, args.Location);
            }
            if (_leftPressed && RaisesGenericClick && args.Button == MouseButtons.Left && ClientRectangle.Contains(args.Location))
            {
                OnClick(EventArgs.Empty);
                OnMouseClick(args);
            }
            _leftPressed = false;
            InputState.Update(e.KeyModifiers, p.Properties);
        }, RoutingStrategies.Bubble, handledEventsToo: true);

        host.AddHandler(InputElement.PointerMovedEvent, (_, e) =>
        {
            if (!IsOwnEvent(e)) return;
            PointerPoint p = e.GetCurrentPoint(host);
            InputState.Update(e.KeyModifiers, p.Properties);
            OnMouseMove(InputState.ToMouseArgs(p, 0));
        }, RoutingStrategies.Bubble, handledEventsToo: true);

        host.PointerEntered += (_, _) => { if (!_mouseInside) { _mouseInside = true; OnMouseEnter(EventArgs.Empty); } };
        host.PointerExited += (_, _) => { if (_mouseInside) { _mouseInside = false; OnMouseLeave(EventArgs.Empty); } };

        host.AddHandler(InputElement.PointerWheelChangedEvent, (_, e) =>
        {
            if (!IsOwnEvent(e)) return;
            PointerPoint p = e.GetCurrentPoint(host);
            OnMouseWheel(new MouseEventArgs(MouseButtons.None, 0, (int)p.Position.X, (int)p.Position.Y, (int)(e.Delta.Y * 120)));
        }, RoutingStrategies.Bubble, handledEventsToo: true);

        host.AddHandler(InputElement.KeyDownEvent, (_, e) =>
        {
            if (s_traceInput) Console.Error.WriteLine($"[shim-input] key {e.Key} host={GetType().Name}({Name}) own={IsOwnEvent(e)} src={(e.Source as Visual)?.GetType().Name}");
            if (!IsOwnEvent(e)) return;
            KeyEventArgs args = InputState.ToKeyArgs(e);
            OnPreviewKeyDown(new PreviewKeyDownEventArgs(args.KeyData));
            OnKeyDown(args);
            if (args.Handled || args.SuppressKeyPress) e.Handled = true;
        }, RoutingStrategies.Bubble, handledEventsToo: false);

        host.AddHandler(InputElement.KeyUpEvent, (_, e) =>
        {
            if (!IsOwnEvent(e)) return;
            KeyEventArgs args = InputState.ToKeyArgs(e);
            OnKeyUp(args);
            if (args.Handled) e.Handled = true;
        }, RoutingStrategies.Bubble, handledEventsToo: false);

        host.AddHandler(InputElement.TextInputEvent, (_, e) =>
        {
            if (!IsOwnEvent(e) || string.IsNullOrEmpty(e.Text)) return;
            foreach (char ch in e.Text)
            {
                KeyPressEventArgs args = new(ch);
                OnKeyPress(args);
                if (args.Handled) e.Handled = true;
            }
        }, RoutingStrategies.Tunnel, handledEventsToo: false);

        host.AddHandler(InputElement.GotFocusEvent, (_, e) =>
        {
            if (!IsOwnEvent(e)) return;
            OnEnter(EventArgs.Empty);
            OnGotFocus(EventArgs.Empty);
        }, RoutingStrategies.Bubble, handledEventsToo: true);

        host.AddHandler(InputElement.LostFocusEvent, (_, e) =>
        {
            if (!IsOwnEvent(e)) return;
            OnLostFocus(EventArgs.Empty);
            OnLeave(EventArgs.Empty);
            System.ComponentModel.CancelEventArgs ce = new();
            if (CausesValidation) { OnValidating(ce); if (!ce.Cancel) OnValidated(EventArgs.Empty); }
        }, RoutingStrategies.Bubble, handledEventsToo: true);
    }
}

/// <summary>
///  Avalonia panel hosting one WinForms control: its native content (stretched) and its child controls
///  (positioned at the bounds computed by the WinForms layout engines). Also provides OnPaint support.
/// </summary>
internal sealed class ShimHost : AC.Panel
{
    public ShimHost(Control owner)
    {
        Owner = owner;
        Background = AM.Brushes.Transparent; // hit-testable like a Win32 window
        ClipToBounds = true;
        Focusable = false;
    }

    public Control Owner { get; }

    private static Control? OwnerOf(AC.Control c) => (c as ShimHost)?.Owner;

    protected override Avalonia.Size MeasureOverride(Avalonia.Size availableSize)
    {
        Rectangle client = Owner.ClientRectangle;
        foreach (AC.Control child in Children)
        {
            Control? o = OwnerOf(child);
            child.Measure(o is null ? new Avalonia.Size(client.Width, client.Height) : new Avalonia.Size(o.Width, o.Height));
        }
        return new Avalonia.Size(client.Width, client.Height);
    }

    protected override Avalonia.Size ArrangeOverride(Avalonia.Size finalSize)
    {
        foreach (AC.Control child in Children)
        {
            Control? o = OwnerOf(child);
            child.Arrange(o is null ? new Rect(finalSize) : new Rect(o.Left, o.Top, o.Width, o.Height));
        }
        return finalSize;
    }

    /// <summary>Bottom-most child that renders the WinForms OnPaintBackground/OnPaint output.</summary>
    internal PaintLayer Painter { get; private set; } = null!;

    internal void AttachPainter()
    {
        Painter = new PaintLayer(Owner);
        Children.Insert(0, Painter);
    }
}

internal sealed class PaintLayer : AC.Control
{
    private readonly Control _owner;
    public PaintLayer(Control owner) { _owner = owner; IsHitTestVisible = false; }

    [ThreadStatic] private static int t_renderDepth;
    internal static bool InRender => t_renderDepth > 0;

    public override void Render(AM.DrawingContext context)
    {
        t_renderDepth++;
        try
        {
            using Graphics g = new(context);
            _owner.RaisePaint(new PaintEventArgs(g, _owner.ClientRectangle));
        }
        finally
        {
            t_renderDepth--;
        }
    }
}
