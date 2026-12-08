using System.Drawing.Drawing2D;
using System.Drawing.Text;
using Avalonia;
using AM = Avalonia.Media;

namespace System.Drawing;

public abstract class Brush : MarshalByRefObject, ICloneable, IDisposable
{
    internal abstract AM.IBrush ToAvalonia();
    public abstract object Clone();
    public void Dispose() { }
}

public sealed class SolidBrush : Brush
{
    public SolidBrush(Color color) { Color = color; }
    public Color Color { get; set; }
    internal override AM.IBrush ToAvalonia() => new AM.Immutable.ImmutableSolidColorBrush(Color.ToAvalonia());
    public override object Clone() => new SolidBrush(Color);
}

public sealed class Pen : MarshalByRefObject, ICloneable, IDisposable
{
    public Pen(Color color, float width = 1f) { Color = color; Width = width; }
    public Pen(Brush brush, float width = 1f) { Color = brush is SolidBrush s ? s.Color : Color.Black; Width = width; }
    public Color Color { get; set; }
    public float Width { get; set; }
    public DashStyle DashStyle { get; set; }
    public float[] DashPattern { get; set; } = [];
    public LineCap StartCap { get; set; }
    public LineCap EndCap { get; set; }
    public LineJoin LineJoin { get; set; }
    public PenAlignment Alignment { get; set; }
    internal AM.IPen ToAvalonia() => new AM.Immutable.ImmutablePen(new AM.Immutable.ImmutableSolidColorBrush(Color.ToAvalonia()), Width,
        DashStyle switch
        {
            DashStyle.Solid => null,
            DashStyle.Dot => new AM.Immutable.ImmutableDashStyle([1, 1], 0),
            DashStyle.Dash => new AM.Immutable.ImmutableDashStyle([3, 1], 0),
            DashStyle.DashDot => new AM.Immutable.ImmutableDashStyle([3, 1, 1, 1], 0),
            DashStyle.DashDotDot => new AM.Immutable.ImmutableDashStyle([3, 1, 1, 1, 1, 1], 0),
            _ => DashPattern.Length > 0 ? new AM.Immutable.ImmutableDashStyle(DashPattern.Select(d => (double)d), 0) : null,
        },
        StartCap switch { LineCap.Round or LineCap.RoundAnchor => AM.PenLineCap.Round, LineCap.Square or LineCap.SquareAnchor => AM.PenLineCap.Square, _ => AM.PenLineCap.Flat },
        LineJoin switch { LineJoin.Round => AM.PenLineJoin.Round, LineJoin.Bevel => AM.PenLineJoin.Bevel, _ => AM.PenLineJoin.Miter });
    public Brush Brush { get => new SolidBrush(Color); set => Color = value is SolidBrush s ? s.Color : Color; }
    public void SetLineCap(LineCap startCap, LineCap endCap, DashCap dashCap) { StartCap = startCap; EndCap = endCap; }
    public object Clone() => new Pen(Color, Width) { DashStyle = DashStyle, DashPattern = DashPattern, StartCap = StartCap, EndCap = EndCap, LineJoin = LineJoin };
    public void Dispose() { }
}

public sealed class StringFormat : MarshalByRefObject, ICloneable, IDisposable
{
    public StringFormat() { }
    public StringFormat(StringFormatFlags options) { FormatFlags = options; }
    public StringFormat(StringFormat format) { Alignment = format.Alignment; LineAlignment = format.LineAlignment; FormatFlags = format.FormatFlags; Trimming = format.Trimming; }
    public StringAlignment Alignment { get; set; }
    public StringAlignment LineAlignment { get; set; }
    public StringFormatFlags FormatFlags { get; set; }
    public StringTrimming Trimming { get; set; }
    public HotkeyPrefix HotkeyPrefix { get; set; }
    private float _firstTab;
    private float[] _tabStops = [];
    public void SetTabStops(float firstTabOffset, float[] tabStops) { _firstTab = firstTabOffset; _tabStops = tabStops; }
    public float[] GetTabStops(out float firstTabOffset) { firstTabOffset = _firstTab; return _tabStops; }
    public static StringFormat GenericDefault => new();
    public static StringFormat GenericTypographic => new();
    public object Clone() => new StringFormat(this);
    public void Dispose() { }
}

/// <summary>
/// GDI+ style drawing surface on top of an Avalonia <see cref="AM.DrawingContext"/>.
/// Every drawing call becomes an operation that carries a snapshot of the GDI+ state (world transform and
/// device clip), so SetClip/ResetClip/Save/Restore keep GDI+ semantics (a clip replaces, not intersects).
/// On screen (OnPaint) operations run immediately; on a <see cref="Bitmap"/> they are queued on the bitmap and
/// replayed on the UI thread when the bitmap is next read, which also makes drawing into bitmaps from
/// background threads safe (the revision graph renders its cache that way).
/// </summary>
public sealed class Graphics : MarshalByRefObject, IDisposable, System.Windows.Forms.IDeviceContext
{
    private readonly AM.DrawingContext? _context;
    private readonly Bitmap? _target;
    private Avalonia.Matrix _transform = Avalonia.Matrix.Identity;
    private Rect? _clip; // device coordinates; null = infinite
    private readonly Stack<(Avalonia.Matrix Transform, Rect? Clip)> _saved = new();
    private bool _disposed;

    internal Graphics(AM.DrawingContext context) { _context = context; }
    private Graphics(Bitmap image) { _target = image; }

    public static Graphics FromImage(Image image) => new((Bitmap)image);
    public static Graphics FromHwnd(IntPtr hwnd) => FromImage(new Bitmap(1, 1));
    public static Graphics FromHdc(IntPtr hdc) => FromImage(new Bitmap(1, 1));

    public SmoothingMode SmoothingMode { get; set; }
    public TextRenderingHint TextRenderingHint { get; set; }
    public InterpolationMode InterpolationMode { get; set; }
    public PixelOffsetMode PixelOffsetMode { get; set; }
    public CompositingQuality CompositingQuality { get; set; }
    public CompositingMode CompositingMode { get; set; }
    public float DpiX => 96f;
    public float DpiY => 96f;
    public GraphicsUnit PageUnit { get; set; } = GraphicsUnit.Display;
    public float PageScale { get; set; } = 1f;
    public Point RenderingOrigin { get; set; }

    // ---- state ---------------------------------------------------------------------------------------------

    private static readonly RectangleF s_infinite = new(-4194304, -4194304, 8388608, 8388608);

    public RectangleF ClipBounds
    {
        get
        {
            if (_clip is not Rect c) return s_infinite;
            Rect w = _transform.TryInvert(out Avalonia.Matrix inv) ? c.TransformToAABB(inv) : c;
            return new RectangleF((float)w.X, (float)w.Y, (float)w.Width, (float)w.Height);
        }
    }
    public RectangleF VisibleClipBounds => _target is { } t ? RectangleF.Intersect(ClipBounds, new RectangleF(0, 0, t.Width, t.Height)) : ClipBounds;
    public bool IsClipEmpty => _clip is Rect c && (c.Width <= 0 || c.Height <= 0);
    public bool IsVisibleClipEmpty => IsClipEmpty;

    public Region Clip
    {
        get => _clip is null ? new Region() : new Region(ClipBounds);
        set => _clip = value.IsInfiniteRegion ? null : ToDevice(value.BoundsF);
    }

    private Rect ToDevice(RectangleF r) => r.ToAvalonia().TransformToAABB(_transform);

    public void SetClip(Rectangle rect) => _clip = ToDevice(rect);
    public void SetClip(RectangleF rect) => _clip = ToDevice(rect);
    public void SetClip(Rectangle rect, CombineMode mode) => SetClip((RectangleF)rect, mode);
    public void SetClip(RectangleF rect, CombineMode mode)
    {
        if (mode == CombineMode.Intersect) IntersectClip(rect);
        else if (mode == CombineMode.Replace) SetClip(rect);
    }
    public void SetClip(Region region, CombineMode mode)
    {
        if (region.IsInfiniteRegion) { if (mode == CombineMode.Replace) ResetClip(); return; }
        SetClip(region.BoundsF, mode);
    }
    public void SetClip(Graphics g) { _clip = g._clip; }
    public void SetClip(GraphicsPath path) => SetClip(path.GetBounds());
    public void SetClip(GraphicsPath path, CombineMode mode) => SetClip(path.GetBounds(), mode);
    public void IntersectClip(Rectangle rect) => IntersectClip((RectangleF)rect);
    public void IntersectClip(RectangleF rect)
    {
        Rect d = ToDevice(rect);
        _clip = _clip is Rect c ? c.Intersect(d) : d;
    }
    public void IntersectClip(Region region) { if (!region.IsInfiniteRegion) IntersectClip(region.BoundsF); }
    public void ExcludeClip(Rectangle rect) { }
    public void ExcludeClip(Region region) { }
    public void ResetClip() => _clip = null;
    public void TranslateClip(int dx, int dy) { if (_clip is Rect c) _clip = c.Translate(new Vector(dx, dy)); }
    public void TranslateClip(float dx, float dy) { if (_clip is Rect c) _clip = c.Translate(new Vector(dx, dy)); }
    public bool IsVisible(Point p) => IsVisible(new RectangleF(p.X, p.Y, 1, 1));
    public bool IsVisible(int x, int y) => IsVisible(new Point(x, y));
    public bool IsVisible(Rectangle r) => IsVisible((RectangleF)r);
    public bool IsVisible(RectangleF r) => _clip is not Rect c || c.Intersects(ToDevice(r));

    public Drawing2D.Matrix Transform
    {
        get => new(_transform);
        set => _transform = value.Value;
    }
    public void TranslateTransform(float dx, float dy) => TranslateTransform(dx, dy, MatrixOrder.Prepend);
    public void TranslateTransform(float dx, float dy, MatrixOrder order) => Apply(Avalonia.Matrix.CreateTranslation(dx, dy), order);
    public void ScaleTransform(float sx, float sy) => ScaleTransform(sx, sy, MatrixOrder.Prepend);
    public void ScaleTransform(float sx, float sy, MatrixOrder order) => Apply(Avalonia.Matrix.CreateScale(sx, sy), order);
    public void RotateTransform(float angle) => RotateTransform(angle, MatrixOrder.Prepend);
    public void RotateTransform(float angle, MatrixOrder order) => Apply(Avalonia.Matrix.CreateRotation(angle * Math.PI / 180), order);
    public void MultiplyTransform(Drawing2D.Matrix matrix) => MultiplyTransform(matrix, MatrixOrder.Prepend);
    public void MultiplyTransform(Drawing2D.Matrix matrix, MatrixOrder order) => Apply(matrix.Value, order);
    public void ResetTransform() => _transform = Avalonia.Matrix.Identity;
    private void Apply(Avalonia.Matrix m, MatrixOrder order) => _transform = order == MatrixOrder.Prepend ? m * _transform : _transform * m;

    public GraphicsState Save() { _saved.Push((_transform, _clip)); return new GraphicsState(_saved.Count); }
    public void Restore(GraphicsState state) => RestoreTo(state.Depth);
    public Drawing2D.GraphicsContainer BeginContainer() { _saved.Push((_transform, _clip)); return new(_saved.Count); }
    public Drawing2D.GraphicsContainer BeginContainer(Rectangle dstrect, Rectangle srcrect, GraphicsUnit unit)
    {
        Drawing2D.GraphicsContainer c = BeginContainer();
        TranslateTransform(dstrect.X, dstrect.Y);
        if (srcrect.Width > 0 && srcrect.Height > 0) ScaleTransform((float)dstrect.Width / srcrect.Width, (float)dstrect.Height / srcrect.Height);
        TranslateTransform(-srcrect.X, -srcrect.Y);
        return c;
    }
    public void EndContainer(Drawing2D.GraphicsContainer container) => RestoreTo(container.Depth);
    private void RestoreTo(int depth)
    {
        if (depth <= 0 || depth > _saved.Count) return;
        while (_saved.Count > depth) _saved.Pop();
        (_transform, _clip) = _saved.Pop();
    }

    // ---- operation dispatch ----------------------------------------------------------------------------

    private void Emit(Action<AM.DrawingContext> op)
    {
        if (_disposed) throw new ObjectDisposedException(nameof(Graphics));
        if (_clip is Rect c && (c.Width <= 0 || c.Height <= 0)) return;
        Avalonia.Matrix t = _transform;
        Rect? clip = _clip;
        void Run(AM.DrawingContext ctx)
        {
            AM.DrawingContext.PushedState? cs = clip is Rect r ? ctx.PushClip(r) : null;
            AM.DrawingContext.PushedState? ts = t.IsIdentity ? null : ctx.PushTransform(t);
            try { op(ctx); }
            finally { ts?.Dispose(); cs?.Dispose(); }
        }
        if (_context is not null) Run(_context);
        else _target!.Enqueue(Run);
    }

    // ---- drawing -----------------------------------------------------------------------------------------

    public void Clear(Color color)
    {
        if (_context is not null)
        {
            Emit(ctx => ctx.FillRectangle(new AM.Immutable.ImmutableSolidColorBrush(color.ToAvalonia()), new Rect(-1e5, -1e5, 2e5, 2e5)));
            return;
        }
        // On bitmaps GDI+ Clear replaces pixels (including with transparent): go down to Skia for a real clear.
        Emit(ctx => ctx.Custom(new SkiaClearOperation(color)));
    }

    private void Fill(Brush brush, Rect r) { AM.IBrush b = brush.ToAvalonia(); Emit(ctx => ctx.FillRectangle(b, r)); }
    public void FillRectangle(Brush brush, Rectangle rect) => Fill(brush, rect.ToAvalonia());
    public void FillRectangle(Brush brush, RectangleF rect) => Fill(brush, rect.ToAvalonia());
    public void FillRectangle(Brush brush, int x, int y, int w, int h) => FillRectangle(brush, new Rectangle(x, y, w, h));
    public void FillRectangle(Brush brush, float x, float y, float w, float h) => FillRectangle(brush, new RectangleF(x, y, w, h));
    public void FillRectangles(Brush brush, Rectangle[] rects) { foreach (Rectangle r in rects) FillRectangle(brush, r); }
    public void FillRectangles(Brush brush, RectangleF[] rects) { foreach (RectangleF r in rects) FillRectangle(brush, r); }
    public void FillRegion(Brush brush, Region region) { if (!region.IsInfiniteRegion) FillRectangle(brush, region.BoundsF); }

    public void DrawRectangle(Pen pen, Rectangle rect)
    {
        AM.IPen p = pen.ToAvalonia();
        Rect r = new(rect.X + 0.5, rect.Y + 0.5, Math.Max(0, rect.Width), Math.Max(0, rect.Height));
        Emit(ctx => ctx.DrawRectangle(null, p, r));
    }
    public void DrawRectangle(Pen pen, int x, int y, int w, int h) => DrawRectangle(pen, new Rectangle(x, y, w, h));
    public void DrawRectangle(Pen pen, float x, float y, float w, float h) { AM.IPen p = pen.ToAvalonia(); Rect r = new RectangleF(x, y, w, h).ToAvalonia(); Emit(ctx => ctx.DrawRectangle(null, p, r)); }
    public void DrawRectangle(Pen pen, RectangleF rect) => DrawRectangle(pen, rect.X, rect.Y, rect.Width, rect.Height);
    public void DrawRectangles(Pen pen, Rectangle[] rects) { foreach (Rectangle r in rects) DrawRectangle(pen, r); }

    public void DrawLine(Pen pen, int x1, int y1, int x2, int y2) => DrawLine(pen, (float)x1, y1, x2, y2);
    public void DrawLine(Pen pen, float x1, float y1, float x2, float y2)
    {
        AM.IPen p = pen.ToAvalonia();
        // GDI+ aliased lines cover pixel centres: shift by half a pixel for odd widths.
        double o = ((int)Math.Round(pen.Width) & 1) == 1 ? 0.5 : 0;
        Avalonia.Point a = new(x1 + o, y1 + o), b = new(x2 + o, y2 + o);
        Emit(ctx => ctx.DrawLine(p, a, b));
    }
    public void DrawLine(Pen pen, Point p1, Point p2) => DrawLine(pen, p1.X, p1.Y, p2.X, p2.Y);
    public void DrawLine(Pen pen, PointF p1, PointF p2) => DrawLine(pen, p1.X, p1.Y, p2.X, p2.Y);
    public void DrawLines(Pen pen, Point[] points) => DrawPoly(null, pen, points.Select(p => (PointF)p).ToArray(), false);
    public void DrawLines(Pen pen, PointF[] points) => DrawPoly(null, pen, points, false);

    public void FillEllipse(Brush brush, Rectangle rect) => FillEllipse(brush, (RectangleF)rect);
    public void FillEllipse(Brush brush, RectangleF rect) { AM.IBrush b = brush.ToAvalonia(); Rect r = rect.ToAvalonia(); Emit(ctx => ctx.DrawEllipse(b, null, r)); }
    public void FillEllipse(Brush brush, float x, float y, float w, float h) => FillEllipse(brush, new RectangleF(x, y, w, h));
    public void FillEllipse(Brush brush, int x, int y, int w, int h) => FillEllipse(brush, new RectangleF(x, y, w, h));
    public void DrawEllipse(Pen pen, Rectangle rect) => DrawEllipse(pen, (RectangleF)rect);
    public void DrawEllipse(Pen pen, RectangleF rect) { AM.IPen p = pen.ToAvalonia(); Rect r = rect.ToAvalonia(); Emit(ctx => ctx.DrawEllipse(null, p, r)); }
    public void DrawEllipse(Pen pen, float x, float y, float w, float h) => DrawEllipse(pen, new RectangleF(x, y, w, h));
    public void DrawEllipse(Pen pen, int x, int y, int w, int h) => DrawEllipse(pen, new RectangleF(x, y, w, h));

    public void FillPolygon(Brush brush, Point[] points) => DrawPoly(brush, null, points.Select(p => (PointF)p).ToArray(), true);
    public void FillPolygon(Brush brush, PointF[] points) => DrawPoly(brush, null, points, true);
    public void FillPolygon(Brush brush, Point[] points, FillMode fillMode) => FillPolygon(brush, points);
    public void FillPolygon(Brush brush, PointF[] points, FillMode fillMode) => FillPolygon(brush, points);
    public void DrawPolygon(Pen pen, Point[] points) => DrawPoly(null, pen, points.Select(p => (PointF)p).ToArray(), true);
    public void DrawPolygon(Pen pen, PointF[] points) => DrawPoly(null, pen, points, true);

    private void DrawPoly(Brush? brush, Pen? pen, PointF[] points, bool close)
    {
        if (points.Length < 2) return;
        AM.IBrush? b = brush?.ToAvalonia();
        AM.IPen? p = pen?.ToAvalonia();
        PointF[] pts = (PointF[])points.Clone();
        Emit(ctx =>
        {
            AM.StreamGeometry g = new();
            using (AM.StreamGeometryContext c = g.Open())
            {
                c.BeginFigure(pts[0].ToAvalonia(), b is not null);
                foreach (PointF pt in pts.Skip(1)) c.LineTo(pt.ToAvalonia());
                c.EndFigure(close);
            }
            ctx.DrawGeometry(b, p, g);
        });
    }

    public void DrawBezier(Pen pen, PointF p1, PointF p2, PointF p3, PointF p4)
    {
        AM.IPen p = pen.ToAvalonia();
        Emit(ctx =>
        {
            AM.StreamGeometry g = new();
            using (AM.StreamGeometryContext c = g.Open())
            {
                c.BeginFigure(p1.ToAvalonia(), false);
                c.CubicBezierTo(p2.ToAvalonia(), p3.ToAvalonia(), p4.ToAvalonia());
                c.EndFigure(false);
            }
            ctx.DrawGeometry(null, p, g);
        });
    }
    public void DrawBezier(Pen pen, Point p1, Point p2, Point p3, Point p4) => DrawBezier(pen, (PointF)p1, p2, p3, p4);
    public void DrawBezier(Pen pen, float x1, float y1, float x2, float y2, float x3, float y3, float x4, float y4) => DrawBezier(pen, new PointF(x1, y1), new PointF(x2, y2), new PointF(x3, y3), new PointF(x4, y4));

    public void DrawArc(Pen pen, RectangleF rect, float startAngle, float sweepAngle)
    {
        GraphicsPath path = new();
        path.AddArc(rect, startAngle, sweepAngle);
        DrawPath(pen, path);
    }
    public void DrawArc(Pen pen, Rectangle rect, float startAngle, float sweepAngle) => DrawArc(pen, (RectangleF)rect, startAngle, sweepAngle);
    public void DrawArc(Pen pen, float x, float y, float w, float h, float startAngle, float sweepAngle) => DrawArc(pen, new RectangleF(x, y, w, h), startAngle, sweepAngle);
    public void DrawPie(Pen pen, Rectangle rect, float startAngle, float sweepAngle) => DrawArc(pen, rect, startAngle, sweepAngle);
    public void FillPie(Brush brush, Rectangle rect, float startAngle, float sweepAngle)
    {
        GraphicsPath path = new();
        PointF c = new(rect.X + rect.Width / 2f, rect.Y + rect.Height / 2f);
        path.AddLine(c, c);
        path.AddArc(rect, startAngle, sweepAngle);
        path.CloseFigure();
        FillPath(brush, path);
    }

    public void DrawPath(Pen pen, GraphicsPath path) { AM.IPen p = pen.ToAvalonia(); GraphicsPath copy = (GraphicsPath)path.Clone(); Emit(ctx => ctx.DrawGeometry(null, p, copy.ToGeometry())); }
    public void FillPath(Brush brush, GraphicsPath path) { AM.IBrush b = brush.ToAvalonia(); GraphicsPath copy = (GraphicsPath)path.Clone(); Emit(ctx => ctx.DrawGeometry(b, null, copy.ToGeometry())); }

    // ---- images ------------------------------------------------------------------------------------------

    private void Blit(Image image, Rect? src, Rect dest)
    {
        if (CompositingMode == CompositingMode.SourceCopy && _context is null)
        {
            Rect d = dest;
            Emit(ctx => { using (ctx.PushClip(d)) ctx.Custom(new SkiaClearOperation(Color.Transparent)); });
        }
        Emit(ctx =>
        {
            // Resolve the Avalonia bitmap when the operation runs, so pending drawing into the source is included.
            if (image.AvaloniaBitmap is not { } b) return;
            if (src is Rect s) ctx.DrawImage(b, s, dest);
            else ctx.DrawImage(b, dest);
        });
    }
    public void DrawImage(Image image, Rectangle rect) => Blit(image, null, rect.ToAvalonia());
    public void DrawImage(Image image, RectangleF rect) => Blit(image, null, rect.ToAvalonia());
    public void DrawImage(Image image, int x, int y) => DrawImage(image, new Rectangle(x, y, image.Width, image.Height));
    public void DrawImage(Image image, float x, float y) => DrawImage(image, new RectangleF(x, y, image.Width, image.Height));
    public void DrawImage(Image image, Point p) => DrawImage(image, p.X, p.Y);
    public void DrawImage(Image image, PointF p) => DrawImage(image, p.X, p.Y);
    public void DrawImage(Image image, int x, int y, int w, int h) => DrawImage(image, new Rectangle(x, y, w, h));
    public void DrawImage(Image image, float x, float y, float w, float h) => DrawImage(image, new RectangleF(x, y, w, h));
    public void DrawImage(Image image, Rectangle dest, Rectangle src, GraphicsUnit unit) => Blit(image, src.ToAvalonia(), dest.ToAvalonia());
    public void DrawImage(Image image, RectangleF dest, RectangleF src, GraphicsUnit unit) => Blit(image, src.ToAvalonia(), dest.ToAvalonia());
    public void DrawImage(Image image, int x, int y, Rectangle src, GraphicsUnit unit) => DrawImage(image, new Rectangle(x, y, src.Width, src.Height), src, unit);
    public void DrawImage(Image image, Rectangle dest, int srcX, int srcY, int srcWidth, int srcHeight, GraphicsUnit unit, Imaging.ImageAttributes? attr = null) => DrawImage(image, dest, new Rectangle(srcX, srcY, srcWidth, srcHeight), unit);
    public void DrawImage(Image image, Rectangle dest, float srcX, float srcY, float srcWidth, float srcHeight, GraphicsUnit unit, Imaging.ImageAttributes? attr = null) => DrawImage(image, (RectangleF)dest, new RectangleF(srcX, srcY, srcWidth, srcHeight), unit);
    public void DrawImageUnscaled(Image image, int x, int y) => DrawImage(image, x, y);
    public void DrawImageUnscaled(Image image, Point p) => DrawImage(image, p.X, p.Y);
    public void DrawImageUnscaled(Image image, Rectangle rect) => DrawImage(image, rect.X, rect.Y);
    public void DrawImageUnscaledAndClipped(Image image, Rectangle rect) => DrawImage(image, rect, new Rectangle(0, 0, rect.Width, rect.Height), GraphicsUnit.Pixel);
    public void DrawIcon(Icon icon, Rectangle rect) => DrawImage(icon.ToBitmap(), rect);
    public void DrawIcon(Icon icon, int x, int y) => DrawImage(icon.ToBitmap(), x, y);
    public void DrawIconUnstretched(Icon icon, Rectangle rect) => DrawImage(icon.ToBitmap(), rect.X, rect.Y);

    // ---- text --------------------------------------------------------------------------------------------

    public void DrawString(string? s, Font font, Brush brush, float x, float y) => DrawString(s, font, brush, new RectangleF(x, y, float.PositiveInfinity, float.PositiveInfinity), null);
    public void DrawString(string? s, Font font, Brush brush, PointF p) => DrawString(s, font, brush, p.X, p.Y);
    public void DrawString(string? s, Font font, Brush brush, float x, float y, StringFormat? format) => DrawString(s, font, brush, new RectangleF(x, y, float.PositiveInfinity, float.PositiveInfinity), format);
    public void DrawString(string? s, Font font, Brush brush, PointF p, StringFormat? format) => DrawString(s, font, brush, p.X, p.Y, format);
    public void DrawString(string? s, Font font, Brush brush, RectangleF layout) => DrawString(s, font, brush, layout, null);
    public void DrawString(string? s, Font font, Brush brush, RectangleF layout, StringFormat? format)
    {
        if (string.IsNullOrEmpty(s)) return;
        AM.IBrush b = brush.ToAvalonia();
        Rect r = new(layout.X, layout.Y, layout.Width, layout.Height);
        StringAlignment h = format?.Alignment ?? StringAlignment.Near, v = format?.LineAlignment ?? StringAlignment.Near;
        bool noWrap = format is not null && format.FormatFlags.HasFlag(StringFormatFlags.NoWrap);
        Emit(ctx => TextMetrics.Draw(ctx, s, font, b, r, h, v, wrap: !noWrap));
    }

    /// <summary>Used by TextRenderer: draws already laid out text with the current state.</summary>
    internal void DrawText(string text, Font font, Color color, Rect bounds, StringAlignment h, StringAlignment v, bool wrap, bool ellipsis)
    {
        AM.IBrush b = new AM.Immutable.ImmutableSolidColorBrush(color.ToAvalonia());
        Emit(ctx => TextMetrics.Draw(ctx, text, font, b, bounds, h, v, wrap, ellipsis));
    }

    public SizeF MeasureString(string? text, Font font) => TextMetrics.Measure(text, font);
    public SizeF MeasureString(string? text, Font font, int width) => TextMetrics.Measure(text, font, width);
    public SizeF MeasureString(string? text, Font font, SizeF layoutArea) => TextMetrics.Measure(text, font, (int)layoutArea.Width);
    public SizeF MeasureString(string? text, Font font, int width, StringFormat? format) => TextMetrics.Measure(text, font, width);
    public SizeF MeasureString(string? text, Font font, SizeF layoutArea, StringFormat? format) => TextMetrics.Measure(text, font, (int)layoutArea.Width);
    public SizeF MeasureString(string? text, Font font, PointF origin, StringFormat? format) => TextMetrics.Measure(text, font);
    public SizeF MeasureString(string? text, Font font, SizeF layoutArea, StringFormat? format, out int charactersFitted, out int linesFilled)
    {
        charactersFitted = text?.Length ?? 0;
        linesFilled = 1;
        return TextMetrics.Measure(text, font, (int)layoutArea.Width);
    }
    public Region[] MeasureCharacterRanges(string? text, Font font, RectangleF layoutRect, StringFormat? stringFormat)
        => [new Region(new RectangleF(layoutRect.Location, TextMetrics.Measure(text, font)))];

    // ---- misc --------------------------------------------------------------------------------------------

    public IntPtr GetHdc() => IntPtr.Zero;
    public void ReleaseHdc() { }
    public void ReleaseHdc(IntPtr hdc) { }
    public void Flush() { }
    public void Flush(FlushIntention intention) { }

    public void Dispose() { _disposed = true; }
}

/// <summary>Replaces the pixels inside the current clip with a colour (GDI+ Clear semantics, transparent included).</summary>
internal sealed class SkiaClearOperation : Avalonia.Rendering.SceneGraph.ICustomDrawOperation
{
    private readonly Color _color;
    public SkiaClearOperation(Color color) { _color = color; }
    public Rect Bounds => new(-1e5, -1e5, 2e5, 2e5);
    public bool HitTest(Avalonia.Point p) => false;
    public bool Equals(Avalonia.Rendering.SceneGraph.ICustomDrawOperation? other) => false;
    public void Dispose() { }
    public void Render(AM.ImmediateDrawingContext context)
    {
        if (context.TryGetFeature<Avalonia.Skia.ISkiaSharpApiLeaseFeature>() is not { } feature) return;
        using Avalonia.Skia.ISkiaSharpApiLease lease = feature.Lease();
        lease.SkCanvas.Clear(new SkiaSharp.SKColor(_color.R, _color.G, _color.B, _color.A));
    }
}

public sealed class GraphicsState
{
    internal GraphicsState(int depth) { Depth = depth; }
    internal int Depth { get; }
}

public sealed class Region : MarshalByRefObject, IDisposable
{
    public Region() { IsInfiniteRegion = true; }
    public Region(Rectangle rect) { BoundsF = rect; }
    public Region(RectangleF rect) { BoundsF = rect; }
    public Region(GraphicsPath path) { BoundsF = path.GetBounds(); }
    internal bool IsInfiniteRegion { get; private set; }
    internal RectangleF BoundsF { get; private set; }
    internal Rectangle Bounds => Rectangle.Round(BoundsF);
    public RectangleF GetBounds(Graphics g) => IsInfiniteRegion ? new RectangleF(-4194304, -4194304, 8388608, 8388608) : BoundsF;
    public bool IsInfinite(Graphics g) => IsInfiniteRegion;
    public bool IsEmpty(Graphics g) => !IsInfiniteRegion && (BoundsF.Width <= 0 || BoundsF.Height <= 0);
    public void MakeInfinite() { IsInfiniteRegion = true; }
    public void MakeEmpty() { IsInfiniteRegion = false; BoundsF = RectangleF.Empty; }
    public void Exclude(Rectangle rect) { }
    public void Exclude(RectangleF rect) { }
    public void Exclude(Region region) { }
    public void Intersect(Rectangle rect) => Intersect((RectangleF)rect);
    public void Intersect(RectangleF rect) { BoundsF = IsInfiniteRegion ? rect : RectangleF.Intersect(BoundsF, rect); IsInfiniteRegion = false; }
    public void Intersect(Region region) { if (!region.IsInfiniteRegion) Intersect(region.BoundsF); }
    public void Union(Rectangle rect) => Union((RectangleF)rect);
    public void Union(RectangleF rect) { if (!IsInfiniteRegion) BoundsF = BoundsF.IsEmpty ? rect : RectangleF.Union(BoundsF, rect); }
    public void Union(Region region) { if (region.IsInfiniteRegion) MakeInfinite(); else Union(region.BoundsF); }
    public void Translate(int dx, int dy) { if (!IsInfiniteRegion) BoundsF = new RectangleF(BoundsF.X + dx, BoundsF.Y + dy, BoundsF.Width, BoundsF.Height); }
    public bool IsVisible(Point p) => IsInfiniteRegion || BoundsF.Contains(p);
    public bool IsVisible(Rectangle r) => IsInfiniteRegion || BoundsF.IntersectsWith(r);
    public Region Clone() => IsInfiniteRegion ? new Region() : new Region(BoundsF);
    public void Dispose() { }
}

internal static class AvaloniaConversions
{
    public static AM.Color ToAvalonia(this Color c) => AM.Color.FromArgb(c.A, c.R, c.G, c.B);
    public static Color ToDrawing(this AM.Color c) => Color.FromArgb(c.A, c.R, c.G, c.B);
    public static Rect ToAvalonia(this Rectangle r) => new(r.X, r.Y, Math.Max(0, r.Width), Math.Max(0, r.Height));
    public static Rect ToAvalonia(this RectangleF r) => new(r.X, r.Y, Math.Max(0, r.Width), Math.Max(0, r.Height));
    public static Avalonia.Point ToAvalonia(this PointF p) => new(p.X, p.Y);
    public static Avalonia.Thickness ToAvalonia(this System.Windows.Forms.Padding p) => new(p.Left, p.Top, p.Right, p.Bottom);
}
