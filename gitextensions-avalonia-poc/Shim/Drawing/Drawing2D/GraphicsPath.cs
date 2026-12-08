using AM = Avalonia.Media;

namespace System.Drawing.Drawing2D;

public sealed class GraphicsPath : MarshalByRefObject, ICloneable, IDisposable
{
    private readonly List<Action<AM.StreamGeometryContext>> _ops = [];
    private bool _figureOpen;
    private PointF _last;

    public GraphicsPath() { }
    public GraphicsPath(FillMode fillMode) { FillMode = fillMode; }
    public FillMode FillMode { get; set; }

    private void Ensure(PointF start)
    {
        if (!_figureOpen) { _ops.Add(c => c.BeginFigure(start.ToAv(), true)); _figureOpen = true; }
        else if (start != _last) { _ops.Add(c => c.LineTo(start.ToAv())); }
    }

    public void AddLine(float x1, float y1, float x2, float y2) { PointF a = new(x1, y1), b = new(x2, y2); Ensure(a); _ops.Add(c => c.LineTo(b.ToAv())); _last = b; }
    public void AddLine(int x1, int y1, int x2, int y2) => AddLine((float)x1, y1, x2, y2);
    public void AddLine(Point a, Point b) => AddLine(a.X, a.Y, b.X, b.Y);
    public void AddLine(PointF a, PointF b) => AddLine(a.X, a.Y, b.X, b.Y);
    public void AddLines(PointF[] points) { for (int i = 1; i < points.Length; i++) AddLine(points[i - 1], points[i]); }
    public void AddLines(Point[] points) { for (int i = 1; i < points.Length; i++) AddLine(points[i - 1], points[i]); }
    public void AddBezier(float x1, float y1, float x2, float y2, float x3, float y3, float x4, float y4) => AddBezier(new PointF(x1, y1), new PointF(x2, y2), new PointF(x3, y3), new PointF(x4, y4));
    public void AddBezier(int x1, int y1, int x2, int y2, int x3, int y3, int x4, int y4) => AddBezier(new PointF(x1, y1), new PointF(x2, y2), new PointF(x3, y3), new PointF(x4, y4));
    public void AddBezier(Point p1, Point p2, Point p3, Point p4) => AddBezier((PointF)p1, p2, p3, p4);
    public void AddBezier(PointF p1, PointF p2, PointF p3, PointF p4) { Ensure(p1); _ops.Add(c => c.CubicBezierTo(p2.ToAv(), p3.ToAv(), p4.ToAv())); _last = p4; }
    public void AddArc(RectangleF rect, float startAngle, float sweepAngle)
    {
        double a0 = startAngle * Math.PI / 180, a1 = (startAngle + sweepAngle) * Math.PI / 180;
        float rx = rect.Width / 2, ry = rect.Height / 2, cx = rect.X + rx, cy = rect.Y + ry;
        PointF s = new((float)(cx + rx * Math.Cos(a0)), (float)(cy + ry * Math.Sin(a0)));
        PointF e = new((float)(cx + rx * Math.Cos(a1)), (float)(cy + ry * Math.Sin(a1)));
        Ensure(s);
        _ops.Add(c => c.ArcTo(e.ToAv(), new Avalonia.Size(rx, ry), 0, Math.Abs(sweepAngle) > 180, sweepAngle > 0 ? AM.SweepDirection.Clockwise : AM.SweepDirection.CounterClockwise));
        _last = e;
    }
    public void AddArc(Rectangle rect, float startAngle, float sweepAngle) => AddArc((RectangleF)rect, startAngle, sweepAngle);
    public void AddArc(float x, float y, float w, float h, float startAngle, float sweepAngle) => AddArc(new RectangleF(x, y, w, h), startAngle, sweepAngle);
    public void AddArc(int x, int y, int w, int h, float startAngle, float sweepAngle) => AddArc(new RectangleF(x, y, w, h), startAngle, sweepAngle);
    public void AddRectangle(RectangleF r) { CloseFigure(); AddLines([r.Location, new(r.Right, r.Top), new(r.Right, r.Bottom), new(r.Left, r.Bottom), r.Location]); CloseFigure(); }
    public void AddRectangle(Rectangle r) => AddRectangle((RectangleF)r);
    public void AddEllipse(RectangleF r) { CloseFigure(); AddArc(r, 0, 180); AddArc(r, 180, 180); CloseFigure(); }
    public void AddEllipse(Rectangle r) => AddEllipse((RectangleF)r);
    public void AddPolygon(PointF[] points) { CloseFigure(); AddLines(points); CloseFigure(); }
    public void AddPolygon(Point[] points) { CloseFigure(); AddLines(points); CloseFigure(); }
    public void CloseFigure() { if (_figureOpen) { _ops.Add(c => c.EndFigure(true)); _figureOpen = false; } }
    public void CloseAllFigures() => CloseFigure();
    public void StartFigure() => CloseFigure();
    public void Reset() { _ops.Clear(); _figureOpen = false; }
    public RectangleF GetBounds() { AM.Geometry g = ToGeometry(); return new RectangleF((float)g.Bounds.X, (float)g.Bounds.Y, (float)g.Bounds.Width, (float)g.Bounds.Height); }

    internal AM.Geometry ToGeometry()
    {
        AM.StreamGeometry g = new();
        using AM.StreamGeometryContext c = g.Open();
        c.SetFillRule(FillMode == FillMode.Winding ? AM.FillRule.NonZero : AM.FillRule.EvenOdd);
        foreach (var op in _ops) op(c);
        if (_figureOpen) c.EndFigure(false);
        return g;
    }

    public object Clone() { GraphicsPath p = new(FillMode); p._ops.AddRange(_ops); p._figureOpen = _figureOpen; p._last = _last; return p; }
    public void Dispose() { }
}

internal static class PathExt
{
    public static Avalonia.Point ToAv(this PointF p) => new(p.X, p.Y);
}

public sealed class Matrix : MarshalByRefObject, IDisposable
{
    internal Avalonia.Matrix Value { get; private set; } = Avalonia.Matrix.Identity;
    public Matrix() { }
    internal Matrix(Avalonia.Matrix m) { Value = m; }
    public Matrix(float m11, float m12, float m21, float m22, float dx, float dy) { Value = new Avalonia.Matrix(m11, m12, m21, m22, dx, dy); }
    public float[] Elements => [(float)Value.M11, (float)Value.M12, (float)Value.M21, (float)Value.M22, (float)Value.M31, (float)Value.M32];
    public float OffsetX => (float)Value.M31;
    public float OffsetY => (float)Value.M32;
    public bool IsIdentity => Value.IsIdentity;
    public bool IsInvertible => Value.HasInverse;
    private void Apply(Avalonia.Matrix m, MatrixOrder order) => Value = order == MatrixOrder.Prepend ? m * Value : Value * m;
    public void Translate(float x, float y) => Translate(x, y, MatrixOrder.Prepend);
    public void Translate(float x, float y, MatrixOrder order) => Apply(Avalonia.Matrix.CreateTranslation(x, y), order);
    public void Scale(float x, float y) => Scale(x, y, MatrixOrder.Prepend);
    public void Scale(float x, float y, MatrixOrder order) => Apply(Avalonia.Matrix.CreateScale(x, y), order);
    public void Rotate(float angle) => Rotate(angle, MatrixOrder.Prepend);
    public void Rotate(float angle, MatrixOrder order) => Apply(Avalonia.Matrix.CreateRotation(angle * Math.PI / 180), order);
    public void Multiply(Matrix m) => Multiply(m, MatrixOrder.Prepend);
    public void Multiply(Matrix m, MatrixOrder order) => Apply(m.Value, order);
    public void Invert() { if (Value.TryInvert(out Avalonia.Matrix inv)) Value = inv; }
    public void Reset() => Value = Avalonia.Matrix.Identity;
    public void TransformPoints(PointF[] pts) { for (int i = 0; i < pts.Length; i++) { Avalonia.Point p = new Avalonia.Point(pts[i].X, pts[i].Y).Transform(Value); pts[i] = new PointF((float)p.X, (float)p.Y); } }
    public void TransformPoints(Point[] pts) { for (int i = 0; i < pts.Length; i++) { Avalonia.Point p = new Avalonia.Point(pts[i].X, pts[i].Y).Transform(Value); pts[i] = new Point((int)Math.Round(p.X), (int)Math.Round(p.Y)); } }
    public Matrix Clone() => new(Value);
    public void Dispose() { }
}

public sealed class LinearGradientBrush : Brush
{
    private readonly Color _c1, _c2;
    public LinearGradientBrush(Rectangle rect, Color c1, Color c2, LinearGradientMode mode) { _c1 = c1; _c2 = c2; }
    public LinearGradientBrush(RectangleF rect, Color c1, Color c2, LinearGradientMode mode) { _c1 = c1; _c2 = c2; }
    public LinearGradientBrush(Rectangle rect, Color c1, Color c2, float angle) { _c1 = c1; _c2 = c2; }
    public LinearGradientBrush(Point p1, Point p2, Color c1, Color c2) { _c1 = c1; _c2 = c2; }
    internal override AM.IBrush ToAvalonia() => new AM.SolidColorBrush(_c1.ToAvalonia());
    public override object Clone() => this;
}

public sealed class PathGradientBrush : Brush
{
    private readonly Color _fallback = Color.Gray;
    public PathGradientBrush(GraphicsPath path) { }
    public PathGradientBrush(PointF[] points) { }
    public PathGradientBrush(Point[] points) { }
    public Color CenterColor { get; set; }
    public Color[] SurroundColors { get; set; } = [];
    public PointF CenterPoint { get; set; }
    internal override AM.IBrush ToAvalonia() => new AM.SolidColorBrush((SurroundColors.Length > 0 ? SurroundColors[0] : CenterColor.IsEmpty ? _fallback : CenterColor).ToAvalonia());
    public override object Clone() => this;
}

public sealed class GraphicsContainer : MarshalByRefObject
{
    internal GraphicsContainer(int depth) { Depth = depth; }
    internal int Depth { get; }
}
