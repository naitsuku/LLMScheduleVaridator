using System.ComponentModel;
using System.Drawing.Text;
using AM = Avalonia.Media;

namespace System.Drawing;

/// <summary>Cross-platform replacement of System.Drawing.Font backed by an Avalonia typeface.</summary>
[TypeConverter(typeof(FontConverter))]
public sealed class Font : MarshalByRefObject, ICloneable, IDisposable
{
    public Font(string familyName, float emSize, FontStyle style = FontStyle.Regular, GraphicsUnit unit = GraphicsUnit.Point, byte gdiCharSet = 1, bool gdiVerticalFont = false)
        : this(new FontFamily(familyName), emSize, style, unit)
    {
        GdiCharSet = gdiCharSet;
        GdiVerticalFont = gdiVerticalFont;
    }

    public Font(string familyName, float emSize, GraphicsUnit unit) : this(familyName, emSize, FontStyle.Regular, unit) { }

    public Font(FontFamily family, float emSize, FontStyle style = FontStyle.Regular, GraphicsUnit unit = GraphicsUnit.Point)
    {
        FontFamily = family;
        Size = emSize;
        Style = style;
        Unit = unit;
    }

    public Font(FontFamily family, float emSize, GraphicsUnit unit) : this(family, emSize, FontStyle.Regular, unit) { }

    public Font(Font prototype, FontStyle newStyle) : this(prototype.FontFamily, prototype.Size, newStyle, prototype.Unit) { }

    public FontFamily FontFamily { get; }
    public string Name => FontFamily.Name;
    public string OriginalFontName => Name;
    public float Size { get; }
    public float SizeInPoints => Unit switch
    {
        GraphicsUnit.Pixel => Size * 72f / 96f,
        GraphicsUnit.Inch => Size * 72f,
        GraphicsUnit.Millimeter => Size * 72f / 25.4f,
        GraphicsUnit.Document => Size * 72f / 300f,
        _ => Size,
    };
    public FontStyle Style { get; }
    public GraphicsUnit Unit { get; }
    public byte GdiCharSet { get; } = 1;
    public bool GdiVerticalFont { get; }
    public bool Bold => (Style & FontStyle.Bold) != 0;
    public bool Italic => (Style & FontStyle.Italic) != 0;
    public bool Underline => (Style & FontStyle.Underline) != 0;
    public bool Strikeout => (Style & FontStyle.Strikeout) != 0;
    public bool IsSystemFont => false;
    public string SystemFontName => "";

    /// <summary>Size in device independent pixels as used by Avalonia.</summary>
    public double PixelSize => SizeInPoints * 96.0 / 72.0;
    public int Height => (int)Math.Ceiling(GetHeight());
    public float GetHeight() => (float)(PixelSize * 1.33);
    public float GetHeight(Graphics graphics) => GetHeight();
    public float GetHeight(float dpi) => GetHeight() * dpi / 96f;

    internal AM.Typeface Typeface => new(FontFamily.AvaloniaFamily, Italic ? AM.FontStyle.Italic : AM.FontStyle.Normal, Bold ? AM.FontWeight.Bold : AM.FontWeight.Normal);

    public object Clone() => new Font(FontFamily, Size, Style, Unit);
    public void Dispose() { }
    public IntPtr ToHfont() => IntPtr.Zero;
    public void ToLogFont(object logFont) { }
    public static Font FromHfont(IntPtr hfont) => SystemFonts.DefaultFont;

    public override bool Equals(object? obj) => obj is Font f && f.Name == Name && f.Size == Size && f.Style == Style && f.Unit == Unit;
    public override int GetHashCode() => HashCode.Combine(Name, Size, Style, Unit);
    public override string ToString() => $"[Font: Name={Name}, Size={Size}, Units={(int)Unit}, GdiCharSet={GdiCharSet}, GdiVerticalFont={GdiVerticalFont}]";
}

public sealed class FontFamily : MarshalByRefObject, IDisposable
{
    // Windows UI fonts are mapped onto fonts available on macOS / Linux.
    private static readonly Dictionary<string, string> s_fallbacks = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Segoe UI"] = "Segoe UI, .AppleSystemUIFont, Helvetica Neue, Noto Sans, DejaVu Sans, Inter",
        ["Microsoft Sans Serif"] = "Microsoft Sans Serif, Helvetica Neue, Noto Sans, DejaVu Sans, Inter",
        ["Tahoma"] = "Tahoma, Helvetica Neue, Noto Sans, DejaVu Sans",
        ["Consolas"] = "Consolas, Menlo, SF Mono, DejaVu Sans Mono, Noto Sans Mono, monospace",
        ["Courier New"] = "Courier New, Menlo, DejaVu Sans Mono, monospace",
    };

    public FontFamily(string name) { Name = name; }
    // Design units: em height 2048 like most TrueType fonts; ascent/descent approximated by typical UI font ratios.
    public int GetEmHeight(FontStyle style) => 2048;
    public int GetCellAscent(FontStyle style) => 1854;
    public int GetCellDescent(FontStyle style) => 434;
    public int GetLineSpacing(FontStyle style) => 2355;
    public FontFamily(GenericFontFamilies genericFamily) : this(genericFamily switch
    {
        GenericFontFamilies.Monospace => "Consolas",
        GenericFontFamilies.Serif => "Times New Roman",
        _ => "Segoe UI",
    }) { }

    public string Name { get; }
    public static FontFamily GenericSansSerif => new("Segoe UI");
    public static FontFamily GenericMonospace => new("Consolas");
    public static FontFamily GenericSerif => new("Times New Roman");
    public static FontFamily[] Families => [GenericSansSerif, GenericMonospace, GenericSerif];

    internal AM.FontFamily AvaloniaFamily => new(s_fallbacks.TryGetValue(Name, out string? f) ? f : Name + ", " + s_fallbacks["Segoe UI"]);

    public bool IsStyleAvailable(FontStyle style) => true;
    public void Dispose() { }
    public override bool Equals(object? obj) => obj is FontFamily f && f.Name == Name;
    public override int GetHashCode() => Name.GetHashCode();
    public override string ToString() => $"[FontFamily: Name={Name}]";
}

public static class SystemFonts
{
    public static Font DefaultFont { get; } = new("Segoe UI", 9f);
    public static Font MessageBoxFont => DefaultFont;
    public static Font DialogFont => DefaultFont;
    public static Font MenuFont => DefaultFont;
    public static Font StatusFont => DefaultFont;
    public static Font IconTitleFont => DefaultFont;
    public static Font SmallCaptionFont => DefaultFont;
    public static Font CaptionFont => DefaultFont;
}

public class FontConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string);
    public override object? ConvertFrom(ITypeDescriptorContext? context, System.Globalization.CultureInfo? culture, object value)
    {
        // Format: "Name, 9pt, style=Bold"
        string[] parts = ((string)value).Split(',', StringSplitOptions.TrimEntries);
        float size = 9f;
        FontStyle style = FontStyle.Regular;
        if (parts.Length > 1)
        {
            string s = new(parts[1].TakeWhile(c => char.IsDigit(c) || c == '.').ToArray());
            float.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out size);
        }
        if (parts.Length > 2 && parts[2].StartsWith("style=", StringComparison.OrdinalIgnoreCase))
        {
            Enum.TryParse(parts[2]["style=".Length..], true, out style);
        }
        return new Font(parts[0], size, style);
    }
    public override object? ConvertTo(ITypeDescriptorContext? context, System.Globalization.CultureInfo? culture, object? value, Type destinationType)
        => value is Font f && destinationType == typeof(string) ? $"{f.Name}, {f.SizeInPoints.ToString(System.Globalization.CultureInfo.InvariantCulture)}pt{(f.Style == FontStyle.Regular ? "" : ", style=" + f.Style)}" : base.ConvertTo(context, culture, value, destinationType);
}
