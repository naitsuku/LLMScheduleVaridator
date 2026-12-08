using System.Windows.Forms.VisualStyles;

namespace System.Windows.Forms;

public static class ControlPaint
{
    public static Color Dark(Color c) => Mix(c, Color.Black, 0.33f);
    public static Color Dark(Color c, float percOfDarkDark) => Mix(c, Color.Black, 0.33f + percOfDarkDark * 0.33f);
    public static Color DarkDark(Color c) => Mix(c, Color.Black, 0.66f);
    public static Color Light(Color c) => Mix(c, Color.White, 0.33f);
    public static Color Light(Color c, float percOfLightLight) => Mix(c, Color.White, 0.33f + percOfLightLight * 0.33f);
    public static Color LightLight(Color c) => Mix(c, Color.White, 0.66f);
    private static Color Mix(Color a, Color b, float t) => Color.FromArgb(a.A, (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));

    public static void DrawBorder(Graphics graphics, Rectangle bounds, Color color, ButtonBorderStyle style)
    {
        if (style == ButtonBorderStyle.None) return;
        using Pen pen = new(color) { DashStyle = style == ButtonBorderStyle.Dotted ? System.Drawing.Drawing2D.DashStyle.Dot : style == ButtonBorderStyle.Dashed ? System.Drawing.Drawing2D.DashStyle.Dash : System.Drawing.Drawing2D.DashStyle.Solid };
        graphics.DrawRectangle(pen, bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);
    }
    public static void DrawBorder3D(Graphics graphics, Rectangle rectangle) => DrawBorder(graphics, rectangle, SystemColors.ControlDark, ButtonBorderStyle.Solid);
    public static void DrawBorder3D(Graphics graphics, Rectangle rectangle, Border3DStyle style) => DrawBorder3D(graphics, rectangle);
    public static void DrawFocusRectangle(Graphics graphics, Rectangle rectangle) => DrawBorder(graphics, rectangle, SystemColors.ControlDarkDark, ButtonBorderStyle.Dotted);
    public static void DrawFocusRectangle(Graphics graphics, Rectangle rectangle, Color foreColor, Color backColor) => DrawBorder(graphics, rectangle, foreColor, ButtonBorderStyle.Dotted);
    public static void DrawImageDisabled(Graphics graphics, Image image, int x, int y, Color background) => graphics.DrawImage(image, x, y);
    public static void DrawStringDisabled(Graphics graphics, string? s, Font? font, Color color, RectangleF layoutRectangle, StringFormat? format)
        => graphics.DrawString(s, font ?? Control.DefaultFont, SystemBrushes.GrayText, layoutRectangle, format);
    public static void DrawStringDisabled(IDeviceContext dc, string? s, Font? font, Color color, Rectangle layoutRectangle, TextFormatFlags format)
        => TextRenderer.DrawText(dc, s, font, layoutRectangle, SystemColors.GrayText, format);
    public static void DrawButton(Graphics graphics, Rectangle rectangle, ButtonState state) { graphics.FillRectangle(SystemBrushes.Control, rectangle); DrawBorder3D(graphics, rectangle); }
    public static void DrawCheckBox(Graphics graphics, Rectangle rectangle, ButtonState state) => CheckBoxRenderer.DrawCheckBox(graphics, rectangle.Location, (state & ButtonState.Checked) != 0 ? CheckBoxState.CheckedNormal : CheckBoxState.UncheckedNormal);
    public static void DrawSizeGrip(Graphics graphics, Color backColor, Rectangle bounds) { }
}

public static class CheckBoxRenderer
{
    public static bool RenderMatchingApplicationState { get; set; } = true;
    public static Size GetGlyphSize(Graphics g, CheckBoxState state) => new(13, 13);
    public static void DrawCheckBox(Graphics g, Point glyphLocation, CheckBoxState state)
    {
        Rectangle r = new(glyphLocation, new Size(13, 13));
        g.FillRectangle(SystemBrushes.Window, r);
        g.DrawRectangle(SystemPens.ControlDarkDark, r.X, r.Y, 12, 12);
        if (state is CheckBoxState.CheckedNormal or CheckBoxState.CheckedHot or CheckBoxState.CheckedPressed or CheckBoxState.CheckedDisabled)
        {
            using Pen p = new(SystemColors.ControlText, 2f);
            g.DrawLines(p, [new Point(r.X + 3, r.Y + 6), new Point(r.X + 5, r.Y + 9), new Point(r.X + 10, r.Y + 3)]);
        }
    }
}

public static class SendKeys
{
    public static void Send(string keys) { }
    public static void SendWait(string keys) { }
    public static void Flush() { }
}
