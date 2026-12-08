namespace System.Drawing;

public static class SystemIcons
{
    private static Icon Blank() => Icon.FromBitmap(new Bitmap(32, 32));
    public static Icon Application { get; } = Blank();
    public static Icon Asterisk { get; } = Blank();
    public static Icon Error { get; } = Blank();
    public static Icon Exclamation { get; } = Blank();
    public static Icon Hand { get; } = Blank();
    public static Icon Information { get; } = Blank();
    public static Icon Question { get; } = Blank();
    public static Icon Warning { get; } = Blank();
    public static Icon WinLogo { get; } = Blank();
    public static Icon Shield { get; } = Blank();
}

[AttributeUsage(AttributeTargets.Class)]
public class ToolboxBitmapAttribute : Attribute
{
    public ToolboxBitmapAttribute(string imageFile) { }
    public ToolboxBitmapAttribute(Type t) { }
    public ToolboxBitmapAttribute(Type t, string name) { }
}
