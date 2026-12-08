using System.ComponentModel;

namespace System.Windows.Forms;

[TypeConverter(typeof(PaddingConverter))]
public struct Padding : IEquatable<Padding>
{
    public Padding(int all) { Left = Top = Right = Bottom = all; }
    public Padding(int left, int top, int right, int bottom) { Left = left; Top = top; Right = right; Bottom = bottom; }
    public int Left { get; set; }
    public int Top { get; set; }
    public int Right { get; set; }
    public int Bottom { get; set; }
    public int All
    {
        readonly get => Left == Top && Top == Right && Right == Bottom ? Left : -1;
        set { Left = Top = Right = Bottom = value; }
    }
    public readonly int Horizontal => Left + Right;
    public readonly int Vertical => Top + Bottom;
    public readonly Size Size => new(Horizontal, Vertical);
    public static readonly Padding Empty = new(0);
    public static Padding Add(Padding p1, Padding p2) => p1 + p2;
    public static Padding Subtract(Padding p1, Padding p2) => p1 - p2;
    public static Padding operator +(Padding a, Padding b) => new(a.Left + b.Left, a.Top + b.Top, a.Right + b.Right, a.Bottom + b.Bottom);
    public static Padding operator -(Padding a, Padding b) => new(a.Left - b.Left, a.Top - b.Top, a.Right - b.Right, a.Bottom - b.Bottom);
    public static bool operator ==(Padding a, Padding b) => a.Equals(b);
    public static bool operator !=(Padding a, Padding b) => !a.Equals(b);
    public readonly bool Equals(Padding o) => Left == o.Left && Top == o.Top && Right == o.Right && Bottom == o.Bottom;
    public override readonly bool Equals(object? obj) => obj is Padding p && Equals(p);
    public override readonly int GetHashCode() => HashCode.Combine(Left, Top, Right, Bottom);
    public override readonly string ToString() => $"{{Left={Left},Top={Top},Right={Right},Bottom={Bottom}}}";
}

public class PaddingConverter : TypeConverter
{
}
