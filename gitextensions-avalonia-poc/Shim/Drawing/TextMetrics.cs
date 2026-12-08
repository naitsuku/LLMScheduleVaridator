using Avalonia;
using Avalonia.Media.TextFormatting;
using AM = Avalonia.Media;

namespace System.Drawing;

/// <summary>Text measuring/drawing shared by Graphics, TextRenderer and control auto-sizing.</summary>
internal static class TextMetrics
{
    public static TextLayout Layout(string text, Font font, AM.IBrush? brush = null, double maxWidth = double.PositiveInfinity, AM.TextAlignment align = AM.TextAlignment.Left, bool wrap = true, bool ellipsis = false)
        => new(text, font.Typeface, font.PixelSize, brush ?? AM.Brushes.Black, align,
            wrap && !double.IsInfinity(maxWidth) ? AM.TextWrapping.Wrap : AM.TextWrapping.NoWrap,
            textTrimming: ellipsis ? AM.TextTrimming.CharacterEllipsis : null,
            maxWidth: double.IsInfinity(maxWidth) || maxWidth <= 0 ? double.PositiveInfinity : maxWidth,
            textDecorations: (font.Underline ? AM.TextDecorations.Underline : null));

    public static SizeF Measure(string? text, Font font, int maxWidth = 0)
    {
        if (string.IsNullOrEmpty(text)) text = " ";
        TextLayout l = Layout(text, font, null, maxWidth > 0 ? maxWidth : double.PositiveInfinity);
        return new SizeF((float)Math.Ceiling(l.WidthIncludingTrailingWhitespace), (float)Math.Ceiling(l.Height));
    }

    public static Size MeasureInt(string? text, Font font, int maxWidth = 0)
    {
        SizeF s = Measure(text, font, maxWidth);
        return new Size((int)Math.Ceiling(s.Width), (int)Math.Ceiling(s.Height));
    }

    public static void Draw(AM.DrawingContext ctx, string text, Font font, AM.IBrush brush, Rect bounds, StringAlignment h, StringAlignment v, bool wrap = true, bool ellipsis = false)
    {
        double maxW = double.IsInfinity(bounds.Width) ? double.PositiveInfinity : bounds.Width;
        TextLayout l = Layout(text, font, brush, maxW, h switch { StringAlignment.Center => AM.TextAlignment.Center, StringAlignment.Far => AM.TextAlignment.Right, _ => AM.TextAlignment.Left }, wrap, ellipsis);
        double y = bounds.Y;
        if (!double.IsInfinity(bounds.Height))
        {
            y += v switch { StringAlignment.Center => (bounds.Height - l.Height) / 2, StringAlignment.Far => bounds.Height - l.Height, _ => 0 };
        }
        using (ctx.PushClip(double.IsInfinity(bounds.Width) || double.IsInfinity(bounds.Height) ? new Rect(bounds.X, bounds.Y, 1e5, 1e5) : bounds))
        {
            l.Draw(ctx, new Avalonia.Point(bounds.X, y));
        }
    }

    /// <summary>Strips WinForms mnemonic markers: "&amp;File" -> "File", "&amp;&amp;" -> "&amp;".</summary>
    public static string StripMnemonic(string? text) => (text ?? "").Replace("&&", "\u0001").Replace("&", "").Replace("\u0001", "&");

    /// <summary>Converts WinForms mnemonics to Avalonia access keys: "&amp;File" -> "_File".</summary>
    public static string ToAccessText(string? text) => (text ?? "").Replace("_", "__").Replace("&&", "\u0001").Replace("&", "_").Replace("\u0001", "&");
}
