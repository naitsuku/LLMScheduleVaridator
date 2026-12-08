using System.ComponentModel;
using AC = Avalonia.Controls;
using AM = Avalonia.Media;

namespace System.Windows.Forms;

public class ScrollableControl : Control
{
    public Point AutoScrollPosition { get; set; }
    public Size AutoScrollMinSize { get; set; }
    public Size AutoScrollMargin { get; set; }
    public HScrollProperties HorizontalScroll { get; } = new();
    public VScrollProperties VerticalScroll { get; } = new();
    public DockPaddingEdges DockPadding => new();
    protected bool HScroll { get; set; }
    protected bool VScroll { get; set; }
    public void ScrollControlIntoView(Control? activeControl) { }
    public void SetAutoScrollMargin(int x, int y) { }
    protected virtual Point ScrollToControl(Control activeControl) => Point.Empty;
    public event ScrollEventHandler? Scroll;
    protected virtual void OnScroll(ScrollEventArgs se) => Scroll?.Invoke(this, se);

    public class DockPaddingEdges { public int All { get; set; } public int Left { get; set; } public int Right { get; set; } public int Top { get; set; } public int Bottom { get; set; } }
}

public abstract class ScrollProperties
{
    public bool Enabled { get; set; } = true;
    public bool Visible { get; set; }
    public int Value { get; set; }
    public int Minimum { get; set; }
    public int Maximum { get; set; } = 100;
    public int SmallChange { get; set; } = 1;
    public int LargeChange { get; set; } = 10;
}
public class HScrollProperties : ScrollProperties { }
public class VScrollProperties : ScrollProperties { }

public class ContainerControl : ScrollableControl, IContainerControl
{
    public SizeF AutoScaleDimensions { get; set; } = new(96f, 96f);
    public AutoScaleMode AutoScaleMode { get; set; } = AutoScaleMode.Inherit;
    public SizeF CurrentAutoScaleDimensions => new(96f, 96f);
    public SizeF AutoScaleFactor => new(1f, 1f);
    public AutoValidate AutoValidate { get; set; }
    public Control? ActiveControl { get; set; }
    public Form? ParentForm => FindForm() is var f && f != this ? f : null;
    public bool ActivateControl(Control active) { ActiveControl = active; active.Focus(); return true; }
    public void PerformAutoScale() { }
    public bool Validate() => true;
    public bool Validate(bool checkAutoValidate) => true;
    public virtual bool ValidateChildren() => true;
    public virtual bool ValidateChildren(ValidationConstraints validationConstraints) => true;
    protected virtual void UpdateDefaultButton() { }
    protected override bool ProcessDialogKey(Keys keyData) => base.ProcessDialogKey(keyData);
    protected bool ProcessTabKey(bool forward) => false;
    protected virtual void OnAutoValidateChanged(EventArgs e) { }
}

public class Panel : ScrollableControl
{
    private BorderStyle _borderStyle;
    protected override Size DefaultSize => new(200, 100);
    public BorderStyle BorderStyle { get => _borderStyle; set { _borderStyle = value; Invalidate(); } }
    public override bool AutoSize { get => base.AutoSize; set => base.AutoSize = value; }
    public AutoSizeMode AutoSizeMode { get => AutoSizeModeInternal; set => SetAutoSizeMode(value); }
    protected override Padding DefaultMargin => new(3);
    internal override Size NonClientSize => _borderStyle == BorderStyle.None ? Size.Empty : new Size(2, 2);
    public override Rectangle DisplayRectangle
    {
        get
        {
            Rectangle r = base.DisplayRectangle;
            return r;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (_borderStyle != BorderStyle.None)
        {
            e.Graphics.DrawRectangle(new Pen(SystemColors.ControlDark), new Rectangle(0, 0, Width - 1, Height - 1));
        }
    }
}

public class UserControl : ContainerControl
{
    protected override Size DefaultSize => new(150, 150);
    public BorderStyle BorderStyle { get; set; }
    public AutoSizeMode AutoSizeMode { get => AutoSizeModeInternal; set => SetAutoSizeMode(value); }
    public event EventHandler? Load;
    protected virtual void OnLoad(EventArgs e) => Load?.Invoke(this, e);
    protected override void OnCreateControl() { base.OnCreateControl(); OnLoad(EventArgs.Empty); }
}

/// <summary>GroupBox: a captioned frame. Children coordinates include the frame (like WinForms).</summary>
public class GroupBox : Control
{
    private FlatStyle _flatStyle = FlatStyle.Standard;
    protected override Size DefaultSize => new(200, 100);
    protected override Padding DefaultPadding => new(3);
    public FlatStyle FlatStyle { get => _flatStyle; set => _flatStyle = value; }
    public AutoSizeMode AutoSizeMode { get => AutoSizeModeInternal; set => SetAutoSizeMode(value); }
    public bool UseCompatibleTextRendering { get; set; }

    public override Rectangle DisplayRectangle
    {
        get
        {
            int top = Font.Height;
            Padding p = Padding;
            return new Rectangle(p.Left, top + p.Top, Math.Max(0, Width - p.Horizontal), Math.Max(0, Height - top - p.Vertical));
        }
    }

    internal override Size GetPreferredSizeCore(Size proposedSize)
    {
        Size s = base.GetPreferredSizeCore(proposedSize);
        return new Size(s.Width, s.Height + Font.Height);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        int textH = Font.Height;
        Size textSize = TextRenderer.MeasureText(Text, Font);
        Pen pen = new(Color.FromArgb(0xDC, 0xDC, 0xDC));
        int y = textH / 2;
        e.Graphics.DrawRectangle(pen, new Rectangle(0, y, Width - 1, Height - y - 1));
        if (!string.IsNullOrEmpty(Text))
        {
            e.Graphics.FillRectangle(new SolidBrush(BackColor), new Rectangle(6, 0, textSize.Width + 2, textH));
            TextRenderer.DrawText(e.Graphics, Text, Font, new Point(7, 0), Enabled ? ForeColor : SystemColors.GrayText);
        }
        base.OnPaint(e);
    }
}
