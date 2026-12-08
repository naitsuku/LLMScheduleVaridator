using Avalonia.Input;
using AKey = Avalonia.Input.Key;

namespace System.Windows.Forms;

/// <summary>Converts Avalonia input to WinForms input types and tracks global input state.</summary>
internal static class InputState
{
    public static Keys Modifiers { get; private set; }
    public static MouseButtons Buttons { get; private set; }
    public static Point ScreenPosition { get; set; }

    /// <summary>On macOS the Command key acts as the WinForms Control modifier so Ctrl+C style shortcuts map to Cmd+C.</summary>
    public static bool MapMetaToControl { get; set; } = OperatingSystem.IsMacOS();

    public static Keys ToModifiers(KeyModifiers m)
    {
        Keys k = Keys.None;
        if ((m & KeyModifiers.Control) != 0) k |= Keys.Control;
        if ((m & KeyModifiers.Meta) != 0 && MapMetaToControl) k |= Keys.Control;
        if ((m & KeyModifiers.Shift) != 0) k |= Keys.Shift;
        if ((m & KeyModifiers.Alt) != 0) k |= Keys.Alt;
        return k;
    }

    public static void Update(KeyModifiers m, PointerPointProperties p)
    {
        Modifiers = ToModifiers(m);
        MouseButtons b = MouseButtons.None;
        if (p.IsLeftButtonPressed) b |= MouseButtons.Left;
        if (p.IsRightButtonPressed) b |= MouseButtons.Right;
        if (p.IsMiddleButtonPressed) b |= MouseButtons.Middle;
        if (p.IsXButton1Pressed) b |= MouseButtons.XButton1;
        if (p.IsXButton2Pressed) b |= MouseButtons.XButton2;
        Buttons = b;
    }

    public static MouseEventArgs ToMouseArgs(PointerPoint p, int clicks, MouseButton? released = null)
    {
        MouseButtons button = (released ?? p.Properties.PointerUpdateKind switch
        {
            PointerUpdateKind.LeftButtonPressed or PointerUpdateKind.LeftButtonReleased => MouseButton.Left,
            PointerUpdateKind.RightButtonPressed or PointerUpdateKind.RightButtonReleased => MouseButton.Right,
            PointerUpdateKind.MiddleButtonPressed or PointerUpdateKind.MiddleButtonReleased => MouseButton.Middle,
            PointerUpdateKind.XButton1Pressed or PointerUpdateKind.XButton1Released => MouseButton.XButton1,
            PointerUpdateKind.XButton2Pressed or PointerUpdateKind.XButton2Released => MouseButton.XButton2,
            _ => MouseButton.None,
        }) switch
        {
            MouseButton.Left => MouseButtons.Left,
            MouseButton.Right => MouseButtons.Right,
            MouseButton.Middle => MouseButtons.Middle,
            MouseButton.XButton1 => MouseButtons.XButton1,
            MouseButton.XButton2 => MouseButtons.XButton2,
            _ => MouseButtons.None,
        };
        return new MouseEventArgs(button, clicks, (int)p.Position.X, (int)p.Position.Y, 0);
    }

    public static KeyEventArgs ToKeyArgs(Avalonia.Input.KeyEventArgs e)
    {
        Modifiers = ToModifiers(e.KeyModifiers);
        return new KeyEventArgs(ToKeys(e.Key) | Modifiers);
    }

    public static Keys ToKeys(AKey key) => key switch
    {
        >= AKey.A and <= AKey.Z => Keys.A + (key - AKey.A),
        >= AKey.D0 and <= AKey.D9 => Keys.D0 + (key - AKey.D0),
        >= AKey.NumPad0 and <= AKey.NumPad9 => Keys.NumPad0 + (key - AKey.NumPad0),
        >= AKey.F1 and <= AKey.F24 => Keys.F1 + (key - AKey.F1),
        AKey.Enter => Keys.Enter,
        AKey.Escape => Keys.Escape,
        AKey.Tab => Keys.Tab,
        AKey.Back => Keys.Back,
        AKey.Delete => Keys.Delete,
        AKey.Insert => Keys.Insert,
        AKey.Home => Keys.Home,
        AKey.End => Keys.End,
        AKey.PageUp => Keys.PageUp,
        AKey.PageDown => Keys.PageDown,
        AKey.Left => Keys.Left,
        AKey.Right => Keys.Right,
        AKey.Up => Keys.Up,
        AKey.Down => Keys.Down,
        AKey.Space => Keys.Space,
        AKey.LeftCtrl or AKey.RightCtrl => Keys.ControlKey,
        AKey.LeftShift or AKey.RightShift => Keys.ShiftKey,
        AKey.LeftAlt or AKey.RightAlt => Keys.Menu,
        AKey.Apps => Keys.Apps,
        AKey.OemPlus => Keys.Oemplus,
        AKey.OemMinus => Keys.OemMinus,
        AKey.OemComma => Keys.Oemcomma,
        AKey.OemPeriod => Keys.OemPeriod,
        _ => Enum.TryParse(key.ToString(), out Keys k) ? k : Keys.None,
    };
}
