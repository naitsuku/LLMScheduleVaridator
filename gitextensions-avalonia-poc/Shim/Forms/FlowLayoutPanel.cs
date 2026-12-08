using System.ComponentModel;
using System.Windows.Forms.Layout;

namespace System.Windows.Forms;

[ProvideProperty("FlowBreak", typeof(Control))]
public class FlowLayoutPanel : Panel, IExtenderProvider
{
    private FlowDirection _flowDirection;
    private bool _wrapContents = true;
    internal readonly HashSet<Control> _breaks = [];

    public override LayoutEngine LayoutEngine => FlowLayout.Instance;
    public FlowDirection FlowDirection { get => _flowDirection; set { _flowDirection = value; PerformLayout(); } }
    public bool WrapContents { get => _wrapContents; set { _wrapContents = value; PerformLayout(); } }
    public FlowLayoutSettings LayoutSettings => new(this);
    public bool GetFlowBreak(Control control) => _breaks.Contains(control);
    public void SetFlowBreak(Control control, bool value) { if (value) _breaks.Add(control); else _breaks.Remove(control); PerformLayout(); }
    bool IExtenderProvider.CanExtend(object obj) => obj is Control c && c.Parent == this;
}

public sealed class FlowLayoutSettings : LayoutSettings
{
    internal FlowLayoutSettings(FlowLayoutPanel owner) { Owner = owner; }
    internal FlowLayoutPanel Owner { get; }
    public FlowDirection FlowDirection { get => Owner.FlowDirection; set => Owner.FlowDirection = value; }
    public bool WrapContents { get => Owner.WrapContents; set => Owner.WrapContents = value; }
    public void SetFlowBreak(object child, bool value) => Owner.SetFlowBreak((Control)child, value);
    public bool GetFlowBreak(object child) => Owner.GetFlowBreak((Control)child);
}

/// <summary>FlowLayoutPanel semantics: sequential placement along the flow direction with optional wrapping.</summary>
internal sealed class FlowLayout : LayoutEngine, ILayoutMeasurer
{
    public static readonly FlowLayout Instance = new();

    private static Size SizeOf(Control c) => c.AutoSize ? c.GetPreferredSize(Size.Empty) : c.Size;

    /// <summary>Lays out in a normalized "left-to-right" space (main axis = X) and maps back.</summary>
    private static List<(Control C, Rectangle R)> Arrange(FlowLayoutPanel p, Rectangle display, bool wrap, out Size extent)
    {
        bool vertical = p.FlowDirection is FlowDirection.TopDown or FlowDirection.BottomUp;
        int mainMax = vertical ? display.Height : display.Width;
        List<(Control C, Rectangle R)> result = [];
        List<(Control C, Rectangle R)> line = [];
        int main = 0, cross = 0, lineCross = 0, maxMain = 0;

        void FlushLine()
        {
            // Stretch Dock=Fill / opposite-anchored controls to the line thickness.
            foreach (var (c, r) in line)
            {
                Rectangle rr = r;
                Padding m = c.Margin;
                int mc = vertical ? m.Horizontal : m.Vertical;
                bool stretch = c.Dock == DockStyle.Fill || (vertical
                    ? (c.Anchor & (AnchorStyles.Left | AnchorStyles.Right)) == (AnchorStyles.Left | AnchorStyles.Right)
                    : (c.Anchor & (AnchorStyles.Top | AnchorStyles.Bottom)) == (AnchorStyles.Top | AnchorStyles.Bottom));
                if (stretch) rr.Height = lineCross - mc;
                result.Add((c, rr));
            }
            line.Clear();
            cross += lineCross;
            lineCross = 0;
            main = 0;
        }

        foreach (Control c in p.Controls.Cast<Control>())
        {
            if (!c.VisibleSelf) continue;
            Size s = SizeOf(c);
            Padding m = c.Margin;
            int sm = vertical ? s.Height : s.Width, sc = vertical ? s.Width : s.Height;
            int mm = vertical ? m.Vertical : m.Horizontal, mc = vertical ? m.Horizontal : m.Vertical;
            if (wrap && main > 0 && main + sm + mm > mainMax) FlushLine();
            int m1 = vertical ? m.Top : m.Left, c1 = vertical ? m.Left : m.Top;
            line.Add((c, new Rectangle(main + m1, cross + c1, sm, sc)));
            main += sm + mm;
            maxMain = Math.Max(maxMain, main);
            lineCross = Math.Max(lineCross, sc + mc);
            if (p.GetFlowBreak(c)) FlushLine();
        }
        if (line.Count > 0) FlushLine();
        extent = vertical ? new Size(cross, maxMain) : new Size(maxMain, cross);

        // Map from the normalized space to the real flow direction.
        for (int i = 0; i < result.Count; i++)
        {
            Rectangle r = result[i].R;
            Rectangle real = p.FlowDirection switch
            {
                FlowDirection.LeftToRight => new Rectangle(display.Left + r.X, display.Top + r.Y, r.Width, r.Height),
                FlowDirection.RightToLeft => new Rectangle(display.Right - r.X - r.Width, display.Top + r.Y, r.Width, r.Height),
                FlowDirection.TopDown => new Rectangle(display.Left + r.Y, display.Top + r.X, r.Height, r.Width),
                _ => new Rectangle(display.Left + r.Y, display.Bottom - r.X - r.Width, r.Height, r.Width),
            };
            result[i] = (result[i].C, real);
        }
        return result;
    }

    public override bool Layout(object container, LayoutEventArgs args)
    {
        FlowLayoutPanel p = (FlowLayoutPanel)container;
        foreach (var (c, r) in Arrange(p, p.DisplayRectangle, p.WrapContents, out _)) c.SetBoundsByLayout(r);
        return false;
    }

    public Size GetPreferredSize(Control container, Size proposedSize)
    {
        FlowLayoutPanel p = (FlowLayoutPanel)container;
        bool wrap = p.WrapContents && proposedSize.Width > 0;
        Rectangle display = new(0, 0, wrap ? proposedSize.Width - p.Padding.Horizontal : int.MaxValue / 2, int.MaxValue / 2);
        Arrange(p, display, wrap, out Size extent);
        return new Size(extent.Width + p.Padding.Horizontal, extent.Height + p.Padding.Vertical);
    }
}
