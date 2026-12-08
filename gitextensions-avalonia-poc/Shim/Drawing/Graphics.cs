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
    internal override AM.IBrush ToAvalonia() => new AM.SolidColorBrush(Color.ToAvalonia());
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
    internal AM.IPen ToAvalonia() => new AM.Pen(new AM.SolidColorBrush(Color.ToAvalonia()), Width,
        DashStyle == DashStyle.Solid ? null : new AM.DashStyle(DashStyle == DashStyle.Dot ? [1, 1] : [3, 1], 0));
    public object Clone() => new Pen(Color, Width) { DashStyle = DashStyle };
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

/// <summary>GDI+ style drawing surface implemented on an Avalonia <see cref="AM.DrawingContext"/>.</summary>
public sealed class Graphics : MarshalByRefObject, IDisposable, System.Windows.Forms.IDeviceContext
{
    private readonly AM.DrawingContext? _context;
    private readonly AM.Imaging.RenderTargetBitmap? _target;
    private readonly Bitmap? _targetImage;
    private readonly Stack<IDisposable> _states = new();

    internal Graphics(AM.DrawingContext context) { _context = context; }

    private Graphics(Bitmap image)
    {
        _targetImage = image;
        _target = new AM.Imaging.RenderTargetBitmap(new PixelSize(image.Width, image.Height));
        _context = _target.CreateDrawingContext();
        if (image.AvaloniaBitmap is { } src)
        {
            _context.DrawImage(src, new Rect(0, 0, image.Width, image.Height));
        }
    }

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
    public RectangleF ClipBounds { get; private set; } = new(0, 0, 100000, 100000);
    public RectangleF VisibleClipBounds => ClipBounds;
    public Region Clip { get; set; } = new();

    private AM.DrawingContext Ctx => _context ?? throw new ObjectDisposedException(nameof(Graphics));

    public void Clear(Color color) => Ctx.FillRectangle(new AM.SolidColorBrush(color.ToAvalonia()), new Rect(-1e5, -1e5, 2e5, 2e5));
    public void FillRectangle(Brush brush, Rectangle rect) => Ctx.FillRectangle(brush.ToAvalonia(), rect.ToAvalonia());
    public void FillRectangle(Brush brush, RectangleF rect) => Ctx.FillRectangle(brush.ToAvalonia(), rect.ToAvalonia());
    public void FillRectangle(Brush brush, int x, int y, int w, int h) => FillRectangle(brush, new Rectangle(x, y, w, h));
    public void FillRectangle(Brush brush, float x, float y, float w, float h) => FillRectangle(brush, new RectangleF(x, y, w, h));
    public void DrawRectangle(Pen pen, Rectangle rect) => Ctx.DrawRectangle(pen.ToAvalonia(), rect.ToAvalonia().Deflate(-0.5).Translate(new Vector(0.5, 0.5)));
    public void DrawRectangle(Pen pen, int x, int y, int w, int h) => DrawRectangle(pen, new Rectangle(x, y, w, h));
    public void DrawRectangle(Pen pen, float x, float y, float w, float h) => Ctx.DrawRectangle(pen.ToAvalonia(), new RectangleF(x, y, w, h).ToAvalonia());
    public void DrawLine(Pen pen, int x1, int y1, int x2, int y2) => DrawLine(pen, (float)x1, y1, x2, y2);
    public void DrawLine(Pen pen, float x1, float y1, float x2, float y2) => Ctx.DrawLine(pen.ToAvalonia(), new Avalonia.Point(x1 + 0.5, y1 + 0.5), new Avalonia.Point(x2 + 0.5, y2 + 0.5));
    public void DrawLine(Pen pen, Point p1, Point p2) => DrawLine(pen, p1.X, p1.Y, p2.X, p2.Y);
    public void DrawLine(Pen pen, PointF p1, PointF p2) => DrawLine(pen, p1.X, p1.Y, p2.X, p2.Y);
    public void FillEllipse(Brush brush, Rectangle rect) => Ctx.DrawEllipse(brush.ToAvalonia(), null, rect.ToAvalonia());
    public void FillEllipse(Brush brush, RectangleF rect) => Ctx.DrawEllipse(brush.ToAvalonia(), null, rect.ToAvalonia());
    public void FillEllipse(Brush brush, float x, float y, float w, float h) => FillEllipse(brush, new RectangleF(x, y, w, h));
    public void DrawEllipse(Pen pen, Rectangle rect) => Ctx.DrawEllipse(null, pen.ToAvalonia(), rect.ToAvalonia());
    public void DrawEllipse(Pen pen, RectangleF rect) => Ctx.DrawEllipse(null, pen.ToAvalonia(), rect.ToAvalonia());
    public void DrawEllipse(Pen pen, float x, float y, float w, float h) => DrawEllipse(pen, new RectangleF(x, y, w, h));
    public void FillPolygon(Brush brush, Point[] points) => DrawPoly(brush, null, points.Select(p => (PointF)p).ToArray());
    public void FillPolygon(Brush brush, PointF[] points) => DrawPoly(brush, null, points);
    public void DrawPolygon(Pen pen, Point[] points) => DrawPoly(null, pen, points.Select(p => (PointF)p).ToArray());
    public void DrawPolygon(Pen pen, PointF[] points) => DrawPoly(null, pen, points);
    public void DrawLines(Pen pen, Point[] points) { for (int i = 1; i < points.Length; i++) DrawLine(pen, points[i - 1], points[i]); }
    public void DrawLines(Pen pen, PointF[] points) { for (int i = 1; i < points.Length; i++) DrawLine(pen, points[i - 1], points[i]); }
    public void DrawBezier(Pen pen, PointF p1, PointF p2, PointF p3, PointF p4)
    {
        AM.StreamGeometry g = new();
        using (AM.StreamGeometryContext c = g.Open())
        {
            c.BeginFigure(p1.ToAvalonia(), false);
            c.CubicBezierTo(p2.ToAvalonia(), p3.ToAvalonia(), p4.ToAvalonia());
        }
        Ctx.DrawGeometry(null, pen.ToAvalonia(), g);
    }
    public void DrawArc(Pen pen, RectangleF rect, float startAngle, float sweepAngle) { }
    public void DrawArc(Pen pen, Rectangle rect, float startAngle, float sweepAngle) { }
    public void DrawPath(Pen pen, GraphicsPath path) => Ctx.DrawGeometry(null, pen.ToAvalonia(), path.ToGeometry());
    public void FillPath(Brush brush, GraphicsPath path) => Ctx.DrawGeometry(brush.ToAvalonia(), null, path.ToGeometry());

    private void DrawPoly(Brush? brush, Pen? pen, PointF[] points)
    {
        if (points.Length < 2) return;
        AM.StreamGeometry g = new();
        using (AM.StreamGeometryContext c = g.Open())
        {
            c.BeginFigure(points[0].ToAvalonia(), brush is not null);
            foreach (PointF p in points.Skip(1)) c.LineTo(p.ToAvalonia());
            c.EndFigure(true);
        }
        Ctx.DrawGeometry(brush?.ToAvalonia(), pen?.ToAvalonia(), g);
    }

    public void DrawImage(Image image, Rectangle rect) { if (image.AvaloniaBitmap is { } b) Ctx.DrawImage(b, rect.ToAvalonia()); }
    public void DrawImage(Image image, RectangleF rect) { if (image.AvaloniaBitmap is { } b) Ctx.DrawImage(b, rect.ToAvalonia()); }
    public void DrawImage(Image image, int x, int y) => DrawImage(image, new Rectangle(x, y, image.Width, image.Height));
    public void DrawImage(Image image, float x, float y) => DrawImage(image, new RectangleF(x, y, image.Width, image.Height));
    public void DrawImage(Image image, Point p) => DrawImage(image, p.X, p.Y);
    public void DrawImage(Image image, int x, int y, int w, int h) => DrawImage(image, new Rectangle(x, y, w, h));
    public void DrawImage(Image image, float x, float y, float w, float h) => DrawImage(image, new RectangleF(x, y, w, h));
    public void DrawImage(Image image, Rectangle dest, Rectangle src, GraphicsUnit unit) { if (image.AvaloniaBitmap is { } b) Ctx.DrawImage(b, src.ToAvalonia(), dest.ToAvalonia()); }
    public void DrawImage(Image image, RectangleF dest, RectangleF src, GraphicsUnit unit) { if (image.AvaloniaBitmap is { } b) Ctx.DrawImage(b, src.ToAvalonia(), dest.ToAvalonia()); }
    public void DrawImage(Image image, Rectangle dest, int srcX, int srcY, int srcWidth, int srcHeight, GraphicsUnit unit, Imaging.ImageAttributes? attr = null) => DrawImage(image, dest, new Rectangle(srcX, srcY, srcWidth, srcHeight), unit);
    public void DrawImageUnscaled(Image image, int x, int y) => DrawImage(image, x, y);
    public void DrawImageUnscaled(Image image, Point p) => DrawImage(image, p.X, p.Y);
    public void DrawImageUnscaled(Image image, Rectangle rect) => DrawImage(image, rect.X, rect.Y);
    public void DrawImage(Image image, PointF p) => DrawImage(image, p.X, p.Y);
    public void DrawIcon(Icon icon, Rectangle rect) => DrawImage(icon.ToBitmap(), rect);
    public void DrawIcon(Icon icon, int x, int y) => DrawImage(icon.ToBitmap(), x, y);

    public void DrawString(string? s, Font font, Brush brush, float x, float y) => DrawString(s, font, brush, new RectangleF(x, y, float.PositiveInfinity, float.PositiveInfinity), null);
    public void DrawString(string? s, Font font, Brush brush, PointF p) => DrawString(s, font, brush, p.X, p.Y);
    public void DrawString(string? s, Font font, Brush brush, float x, float y, StringFormat? format) => DrawString(s, font, brush, new RectangleF(x, y, float.PositiveInfinity, float.PositiveInfinity), format);
    public void DrawString(string? s, Font font, Brush brush, PointF p, StringFormat? format) => DrawString(s, font, brush, p.X, p.Y, format);
    public void DrawString(string? s, Font font, Brush brush, RectangleF layout) => DrawString(s, font, brush, layout, null);
    public void DrawString(string? s, Font font, Brush brush, RectangleF layout, StringFormat? format)
    {
        if (string.IsNullOrEmpty(s)) return;
        TextMetrics.Draw(Ctx, s, font, brush.ToAvalonia(), layout.ToAvalonia(), format?.Alignment ?? StringAlignment.Near, format?.LineAlignment ?? StringAlignment.Near);
    }

    public SizeF MeasureString(string? text, Font font) => TextMetrics.Measure(text, font);
    public SizeF MeasureString(string? text, Font font, int width) => TextMetrics.Measure(text, font, width);
    public SizeF MeasureString(string? text, Font font, SizeF layoutArea) => TextMetrics.Measure(text, font, (int)layoutArea.Width);
    public SizeF MeasureString(string? text, Font font, int width, StringFormat? format) => TextMetrics.Measure(text, font, width);
    public SizeF MeasureString(string? text, Font font, SizeF layoutArea, StringFormat? format) => TextMetrics.Measure(text, font, (int)layoutArea.Width);
    public SizeF MeasureString(string? text, Font font, PointF origin, StringFormat? format) => TextMetrics.Measure(text, font);

    public void SetClip(Rectangle rect) { _states.Push(Ctx.PushClip(rect.ToAvalonia())); ClipBounds = rect; }
    public void SetClip(RectangleF rect) { _states.Push(Ctx.PushClip(rect.ToAvalonia())); ClipBounds = rect; }
    public void SetClip(Rectangle rect, CombineMode mode) => SetClip(rect);
    public void SetClip(Region region, CombineMode mode) { }
    public void SetClip(GraphicsPath path) { }
    public void IntersectClip(Rectangle rect) => SetClip(rect);
    public void ResetClip() { while (_states.Count > 0) _states.Pop().Dispose(); ClipBounds = new(0, 0, 100000, 100000); }
    public void TranslateTransform(float dx, float dy) => _states.Push(Ctx.PushTransform(Avalonia.Matrix.CreateTranslation(dx, dy)));
    public void ResetTransform() { }
    public GraphicsState Save() => new(_states.Count);
    public Drawing2D.GraphicsContainer BeginContainer() => new(_states.Count);
    public Drawing2D.GraphicsContainer BeginContainer(Rectangle dstrect, Rectangle srcrect, GraphicsUnit unit) => new(_states.Count);
    public void EndContainer(Drawing2D.GraphicsContainer container) { while (_states.Count > container.Depth) _states.Pop().Dispose(); }
    public Point RenderingOrigin { get; set; }
    public void Restore(GraphicsState state) { while (_states.Count > state.Depth) _states.Pop().Dispose(); }
    public IntPtr GetHdc() => IntPtr.Zero;
    public void ReleaseHdc() { }
    public void ReleaseHdc(IntPtr hdc) { }
    public void Flush() { }

    public void Dispose()
    {
        while (_states.Count > 0) _states.Pop().Dispose();
        if (_target is not null)
        {
            _context?.Dispose();
            _targetImage!.AvaloniaBitmap = _target;
        }
    }
}

public sealed class GraphicsState
{
    internal GraphicsState(int depth) { Depth = depth; }
    internal int Depth { get; }
}

public sealed class Region : MarshalByRefObject, IDisposable
{
    public Region() { }
    public Region(Rectangle rect) { Bounds = rect; }
    public Region(RectangleF rect) { Bounds = Rectangle.Round(rect); }
    public Region(GraphicsPath path) { }
    internal Rectangle Bounds { get; private set; }
    public RectangleF GetBounds(Graphics g) => Bounds;
    public void Exclude(Rectangle rect) { }
    public void Intersect(Rectangle rect) { }
    public void Union(Rectangle rect) { }
    public bool IsVisible(Point p) => Bounds.Contains(p);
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
