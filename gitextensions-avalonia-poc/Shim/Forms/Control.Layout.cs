using System.ComponentModel;
using System.Windows.Forms.Layout;

namespace System.Windows.Forms;

public partial class Control
{
    // ------------------------------------------------------------------ geometry
    public Rectangle Bounds { get => _bounds; set => SetBounds(value.X, value.Y, value.Width, value.Height, BoundsSpecified.All); }
    public Point Location { get => _bounds.Location; set => SetBounds(value.X, value.Y, _bounds.Width, _bounds.Height, BoundsSpecified.Location); }
    public Size Size { get => _bounds.Size; set => SetBounds(_bounds.X, _bounds.Y, value.Width, value.Height, BoundsSpecified.Size); }
    public int Left { get => _bounds.X; set => SetBounds(value, _bounds.Y, _bounds.Width, _bounds.Height, BoundsSpecified.X); }
    public int Top { get => _bounds.Y; set => SetBounds(_bounds.X, value, _bounds.Width, _bounds.Height, BoundsSpecified.Y); }
    public int Width { get => _bounds.Width; set => SetBounds(_bounds.X, _bounds.Y, value, _bounds.Height, BoundsSpecified.Width); }
    public int Height { get => _bounds.Height; set => SetBounds(_bounds.X, _bounds.Y, _bounds.Width, value, BoundsSpecified.Height); }
    public int Right => _bounds.Right;
    public int Bottom => _bounds.Bottom;

    /// <summary>Size of the non-client area (borders, title bar). Zero for child controls.</summary>
    internal virtual Size NonClientSize => Size.Empty;

    public Size ClientSize
    {
        get => new(Math.Max(0, _bounds.Width - NonClientSize.Width), Math.Max(0, _bounds.Height - NonClientSize.Height));
        set => SetClientSizeCore(value.Width, value.Height);
    }

    protected virtual void SetClientSizeCore(int x, int y) => Size = new Size(x + NonClientSize.Width, y + NonClientSize.Height);
    public Rectangle ClientRectangle => new(Point.Empty, ClientSize);

    public virtual Rectangle DisplayRectangle
    {
        get
        {
            Rectangle r = ClientRectangle;
            Padding p = Padding;
            return new Rectangle(r.X + p.Left, r.Y + p.Top, Math.Max(0, r.Width - p.Horizontal), Math.Max(0, r.Height - p.Vertical));
        }
    }

    public Padding Margin { get => _margin ?? DefaultMargin; set { if (_margin == value) return; _margin = value; MarginChanged?.Invoke(this, EventArgs.Empty); _parent?.PerformLayout(this, nameof(Margin)); } }
    public Padding Padding { get => _padding ?? DefaultPadding; set { if (_padding == value) return; _padding = value; OnPaddingChanged(EventArgs.Empty); PerformLayout(this, nameof(Padding)); } }

    public virtual Size MinimumSize { get => _minimumSize; set { _minimumSize = value; if (value.Width > Width || value.Height > Height) Size = new Size(Math.Max(Width, value.Width), Math.Max(Height, value.Height)); } }
    public virtual Size MaximumSize { get => _maximumSize; set => _maximumSize = value; }

    public virtual DockStyle Dock
    {
        get => _dock;
        set { if (_dock == value) return; _dock = value; DockChanged?.Invoke(this, EventArgs.Empty); _parent?.PerformLayout(this, nameof(Dock)); }
    }

    public virtual AnchorStyles Anchor
    {
        get => _anchor;
        set { _anchor = value; _anchorInfo = null; _parent?.PerformLayout(this, nameof(Anchor)); }
    }

    public virtual bool AutoSize
    {
        get => _autoSize;
        set { if (_autoSize == value) return; _autoSize = value; AutoSizeChanged?.Invoke(this, EventArgs.Empty); _parent?.PerformLayout(this, nameof(AutoSize)); }
    }

    public Size PreferredSize => GetPreferredSize(Size.Empty);
    public virtual Size GetPreferredSize(Size proposedSize) => ApplyMinMax(GetPreferredSizeCore(proposedSize));

    /// <summary>Preferred size of the control. Containers measure their children with their layout engine.</summary>
    internal virtual Size GetPreferredSizeCore(Size proposedSize)
    {
        if (LayoutEngine is ILayoutMeasurer m) return m.GetPreferredSize(this, proposedSize);
        return DefaultLayout.Instance.GetPreferredSize(this, proposedSize);
    }

    internal Size ApplyMinMax(Size s)
    {
        if (_minimumSize.Width > 0) s.Width = Math.Max(s.Width, _minimumSize.Width);
        if (_minimumSize.Height > 0) s.Height = Math.Max(s.Height, _minimumSize.Height);
        if (_maximumSize.Width > 0) s.Width = Math.Min(s.Width, _maximumSize.Width);
        if (_maximumSize.Height > 0) s.Height = Math.Min(s.Height, _maximumSize.Height);
        return s;
    }

    public Point PointToScreen(Point p) { Point o = ScreenOrigin(); return new Point(p.X + o.X, p.Y + o.Y); }
    public Point PointToClient(Point p) { Point o = ScreenOrigin(); return new Point(p.X - o.X, p.Y - o.Y); }
    public Rectangle RectangleToScreen(Rectangle r) => new(PointToScreen(r.Location), r.Size);
    public Rectangle RectangleToClient(Rectangle r) => new(PointToClient(r.Location), r.Size);

    internal virtual Point ScreenOrigin()
    {
        Point o = _parent?.ScreenOrigin() ?? Point.Empty;
        return new Point(o.X + _bounds.X, o.Y + _bounds.Y);
    }

    public void SetBounds(int x, int y, int width, int height) => SetBounds(x, y, width, height, BoundsSpecified.All);

    public void SetBounds(int x, int y, int width, int height, BoundsSpecified specified)
    {
        if ((specified & BoundsSpecified.X) == 0) x = _bounds.X;
        if ((specified & BoundsSpecified.Y) == 0) y = _bounds.Y;
        if ((specified & BoundsSpecified.Width) == 0) width = _bounds.Width;
        if ((specified & BoundsSpecified.Height) == 0) height = _bounds.Height;
        SetBoundsCore(x, y, width, height, specified);
    }

    protected virtual void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
    {
        Size s = ApplyMinMax(new Size(width, height));
        UpdateBounds(x, y, s.Width, s.Height);
        if (!(_parent?._inLayout ?? false))
        {
            // Explicitly positioned by user code: anchors are re-captured relative to the parent.
            _anchorInfo = null;
        }
    }

    protected void UpdateBounds(int x, int y, int width, int height)
    {
        Rectangle old = _bounds;
        Rectangle nb = new(x, y, Math.Max(0, width), Math.Max(0, height));
        if (old == nb) return;
        _bounds = nb;
        OnBoundsUpdated(old);
        if (old.Location != nb.Location)
        {
            OnLocationChanged(EventArgs.Empty);
        }
        if (old.Size != nb.Size)
        {
            OnSizeChanged(EventArgs.Empty);
            OnClientSizeChanged(EventArgs.Empty);
        }
        _parent?.InvalidateNativeArrange();
    }

    internal virtual void OnBoundsUpdated(Rectangle old) { }

    /// <summary>Bounds assignment performed by a layout engine (does not reset anchor information).</summary>
    internal void SetBoundsByLayout(Rectangle r)
    {
        Size s = ApplyMinMax(r.Size);
        UpdateBounds(r.X, r.Y, s.Width, s.Height);
    }

    // ------------------------------------------------------------------ layout
    public virtual LayoutEngine LayoutEngine => DefaultLayout.Instance;
    public bool IsLayoutSuspended => _layoutSuspendCount > 0;
    internal bool LayoutDone { get; private set; }

    public void SuspendLayout() => _layoutSuspendCount++;
    public void ResumeLayout() => ResumeLayout(true);

    public void ResumeLayout(bool performLayout)
    {
        if (_layoutSuspendCount > 0) _layoutSuspendCount--;
        if (_layoutSuspendCount == 0 && performLayout && _layoutPending)
        {
            PerformLayout();
        }
    }

    public void PerformLayout() => PerformLayout(null, null);

    public void PerformLayout(Control? affectedControl, string? affectedProperty)
    {
        if (_isDisposed) return;
        if (_layoutSuspendCount > 0 || _inLayout)
        {
            _layoutPending = true;
            return;
        }
        _layoutPending = false;
        _inLayout = true;
        try
        {
            OnLayout(new LayoutEventArgs(affectedControl, affectedProperty));
            LayoutDone = true;
        }
        finally
        {
            _inLayout = false;
        }
        if (_layoutPending)
        {
            _layoutPending = false;
            _inLayout = true;
            try { OnLayout(new LayoutEventArgs(affectedControl, affectedProperty)); } finally { _inLayout = false; }
        }
        AfterLayout();
    }

    /// <summary>Hook for auto-sized top level windows.</summary>
    internal virtual void AfterLayout()
    {
        // An auto-sized child whose preferred size changed asks its parent to re-layout.
        if (_autoSize && _parent is not null && !_parent._inLayout && _parent.LayoutDone)
        {
            Size pref = GetPreferredSize(Size.Empty);
            if (pref != Size && Dock == DockStyle.None && _parent.LayoutEngine is DefaultLayout)
            {
                _parent.PerformLayout(this, nameof(AutoSize));
            }
        }
    }

    protected virtual void OnLayout(LayoutEventArgs levent)
    {
        Layout?.Invoke(this, levent);
        LayoutEngine.Layout(this, levent);
    }

    /// <summary>Called by a child when something affecting the parent's layout changed.</summary>
    internal void ChildLayoutChanged(Control child, string property)
    {
        if (LayoutDone || IsHandleCreated) PerformLayout(child, property);
        else _layoutPending = true;
    }

    protected virtual void OnSizeChanged(EventArgs e)
    {
        OnResize(EventArgs.Empty);
        SizeChanged?.Invoke(this, e);
    }

    protected virtual void OnResize(EventArgs e)
    {
        if (ResizeRedraw) Invalidate();
        PerformLayout(this, "Bounds");
        Resize?.Invoke(this, e);
    }

    protected virtual void OnClientSizeChanged(EventArgs e) => ClientSizeChanged?.Invoke(this, e);
    protected virtual void OnLocationChanged(EventArgs e) { OnMove(EventArgs.Empty); LocationChanged?.Invoke(this, e); }
    protected virtual void OnMove(EventArgs e) => Move?.Invoke(this, e);
    protected virtual void OnPaddingChanged(EventArgs e) => PaddingChanged?.Invoke(this, e);
    protected virtual void OnMarginChanged(EventArgs e) => MarginChanged?.Invoke(this, e);
    protected virtual void OnAutoSizeChanged(EventArgs e) => AutoSizeChanged?.Invoke(this, e);
    protected virtual void OnDockChanged(EventArgs e) => DockChanged?.Invoke(this, e);

    public event EventHandler? AutoSizeChanged;
    public event EventHandler? DockChanged;
    public event EventHandler? MarginChanged;
    public event EventHandler? PaddingChanged;
    public event EventHandler? SizeChanged;
    public event EventHandler? ClientSizeChanged;
    public event EventHandler? Resize;
    public event EventHandler? LocationChanged;
    public event EventHandler? Move;
    public event LayoutEventHandler? Layout;
}

/// <summary>Distances to the parent's display rectangle captured for anchoring.</summary>
internal sealed record AnchorInfo(int Left, int Top, int Right, int Bottom);
