using System.ComponentModel;

namespace System.Windows.Forms;

public class MouseEventArgs : EventArgs
{
    public MouseEventArgs(MouseButtons button, int clicks, int x, int y, int delta) { Button = button; Clicks = clicks; X = x; Y = y; Delta = delta; }
    public MouseEventArgs(MouseButtons button, int clicks, Point location, int delta) : this(button, clicks, location.X, location.Y, delta) { }
    public MouseButtons Button { get; }
    public int Clicks { get; }
    public int X { get; }
    public int Y { get; }
    public int Delta { get; }
    public Point Location => new(X, Y);
}

public class HandledMouseEventArgs : MouseEventArgs
{
    public HandledMouseEventArgs(MouseButtons button, int clicks, int x, int y, int delta, bool defaultHandledValue = false) : base(button, clicks, x, y, delta) { Handled = defaultHandledValue; }
    public bool Handled { get; set; }
}

public class KeyEventArgs : EventArgs
{
    public KeyEventArgs(Keys keyData) { KeyData = keyData; }
    public Keys KeyData { get; }
    public Keys KeyCode => KeyData & Keys.KeyCode;
    public Keys Modifiers => KeyData & Keys.Modifiers;
    public int KeyValue => (int)KeyCode;
    public bool Alt => (KeyData & Keys.Alt) != 0;
    public bool Control => (KeyData & Keys.Control) != 0;
    public bool Shift => (KeyData & Keys.Shift) != 0;
    public bool Handled { get; set; }
    private bool _suppress;
    public bool SuppressKeyPress { get => _suppress; set { _suppress = value; Handled = value; } }
}

public class KeyPressEventArgs : EventArgs
{
    public KeyPressEventArgs(char keyChar) { KeyChar = keyChar; }
    public char KeyChar { get; set; }
    public bool Handled { get; set; }
}

public class PreviewKeyDownEventArgs : EventArgs
{
    public PreviewKeyDownEventArgs(Keys keyData) { KeyData = keyData; }
    public Keys KeyData { get; }
    public Keys KeyCode => KeyData & Keys.KeyCode;
    public Keys Modifiers => KeyData & Keys.Modifiers;
    public int KeyValue => (int)KeyCode;
    public bool Alt => (KeyData & Keys.Alt) != 0;
    public bool Control => (KeyData & Keys.Control) != 0;
    public bool Shift => (KeyData & Keys.Shift) != 0;
    public bool IsInputKey { get; set; }
}

public class PaintEventArgs : EventArgs, IDisposable
{
    public PaintEventArgs(Graphics graphics, Rectangle clipRect) { Graphics = graphics; ClipRectangle = clipRect; }
    public Graphics Graphics { get; }
    public Rectangle ClipRectangle { get; }
    public void Dispose() { }
}

public class LayoutEventArgs : EventArgs
{
    public LayoutEventArgs(Control? affectedControl, string? affectedProperty) { AffectedControl = affectedControl; AffectedComponent = affectedControl; AffectedProperty = affectedProperty; }
    public LayoutEventArgs(IComponent? affectedComponent, string? affectedProperty) { AffectedComponent = affectedComponent; AffectedControl = affectedComponent as Control; AffectedProperty = affectedProperty; }
    public Control? AffectedControl { get; }
    public IComponent? AffectedComponent { get; }
    public string? AffectedProperty { get; }
}

public class ControlEventArgs : EventArgs
{
    public ControlEventArgs(Control? control) { Control = control; }
    public Control? Control { get; }
}

public class FormClosingEventArgs : CancelEventArgs
{
    public FormClosingEventArgs(CloseReason closeReason, bool cancel) : base(cancel) { CloseReason = closeReason; }
    public CloseReason CloseReason { get; }
}

public class FormClosedEventArgs : EventArgs
{
    public FormClosedEventArgs(CloseReason closeReason) { CloseReason = closeReason; }
    public CloseReason CloseReason { get; }
}

public class DragEventArgs : EventArgs
{
    public DragEventArgs(IDataObject? data, int keyState, int x, int y, DragDropEffects allowedEffect, DragDropEffects effect) { Data = data; KeyState = keyState; X = x; Y = y; AllowedEffect = allowedEffect; Effect = effect; }
    public IDataObject? Data { get; }
    public int KeyState { get; }
    public int X { get; }
    public int Y { get; }
    public DragDropEffects AllowedEffect { get; }
    public DragDropEffects Effect { get; set; }
}

public class GiveFeedbackEventArgs : EventArgs
{
    public GiveFeedbackEventArgs(DragDropEffects effect, bool useDefaultCursors) { Effect = effect; UseDefaultCursors = useDefaultCursors; }
    public DragDropEffects Effect { get; }
    public bool UseDefaultCursors { get; set; }
}

public class QueryContinueDragEventArgs : EventArgs
{
    public QueryContinueDragEventArgs(int keyState, bool escapePressed, DragAction action) { KeyState = keyState; EscapePressed = escapePressed; Action = action; }
    public int KeyState { get; }
    public bool EscapePressed { get; }
    public DragAction Action { get; set; }
}

public class HelpEventArgs : EventArgs
{
    public HelpEventArgs(Point mousePos) { MousePos = mousePos; }
    public Point MousePos { get; }
    public bool Handled { get; set; }
}

public class InvalidateEventArgs : EventArgs
{
    public InvalidateEventArgs(Rectangle invalidRect) { InvalidRect = invalidRect; }
    public Rectangle InvalidRect { get; }
}

public class ItemCheckEventArgs : EventArgs
{
    public ItemCheckEventArgs(int index, CheckState newCheckValue, CheckState currentValue) { Index = index; NewValue = newCheckValue; CurrentValue = currentValue; }
    public int Index { get; }
    public CheckState NewValue { get; set; }
    public CheckState CurrentValue { get; }
}

public class TableLayoutCellPaintEventArgs : PaintEventArgs
{
    public TableLayoutCellPaintEventArgs(Graphics g, Rectangle clipRectangle, Rectangle cellBounds, int column, int row) : base(g, clipRectangle) { CellBounds = cellBounds; Column = column; Row = row; }
    public Rectangle CellBounds { get; }
    public int Column { get; }
    public int Row { get; }
}

public class LinkLabelLinkClickedEventArgs : EventArgs
{
    public LinkLabelLinkClickedEventArgs(LinkLabel.Link? link) : this(link, MouseButtons.Left) { }
    public LinkLabelLinkClickedEventArgs(LinkLabel.Link? link, MouseButtons button) { Link = link; Button = button; }
    public LinkLabel.Link? Link { get; }
    public MouseButtons Button { get; }
}

public class ScrollEventArgs : EventArgs
{
    public ScrollEventArgs(ScrollEventType type, int newValue) { Type = type; NewValue = newValue; }
    public ScrollEventArgs(ScrollEventType type, int oldValue, int newValue, ScrollOrientation scroll = ScrollOrientation.VerticalScroll) { Type = type; OldValue = oldValue; NewValue = newValue; ScrollOrientation = scroll; }
    public ScrollEventType Type { get; }
    public int OldValue { get; }
    public int NewValue { get; set; }
    public ScrollOrientation ScrollOrientation { get; }
}

public delegate void MouseEventHandler(object? sender, MouseEventArgs e);
public delegate void KeyEventHandler(object? sender, KeyEventArgs e);
public delegate void KeyPressEventHandler(object? sender, KeyPressEventArgs e);
public delegate void PreviewKeyDownEventHandler(object? sender, PreviewKeyDownEventArgs e);
public delegate void PaintEventHandler(object? sender, PaintEventArgs e);
public delegate void LayoutEventHandler(object? sender, LayoutEventArgs e);
public delegate void ControlEventHandler(object? sender, ControlEventArgs e);
public delegate void FormClosingEventHandler(object? sender, FormClosingEventArgs e);
public delegate void FormClosedEventHandler(object? sender, FormClosedEventArgs e);
public delegate void DragEventHandler(object? sender, DragEventArgs e);
public delegate void GiveFeedbackEventHandler(object? sender, GiveFeedbackEventArgs e);
public delegate void QueryContinueDragEventHandler(object? sender, QueryContinueDragEventArgs e);
public delegate void HelpEventHandler(object? sender, HelpEventArgs hlpevent);
public delegate void InvalidateEventHandler(object? sender, InvalidateEventArgs e);
public delegate void ItemCheckEventHandler(object? sender, ItemCheckEventArgs e);
public delegate void TableLayoutCellPaintEventHandler(object? sender, TableLayoutCellPaintEventArgs e);
public delegate void LinkLabelLinkClickedEventHandler(object? sender, LinkLabelLinkClickedEventArgs e);
public delegate void ScrollEventHandler(object? sender, ScrollEventArgs e);
public delegate void MethodInvoker();
