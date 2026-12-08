using System.Collections;

namespace System.Windows.Forms.Layout;

public abstract class LayoutEngine
{
    public virtual void InitLayout(object child, BoundsSpecified specified) { }
    public virtual bool Layout(object container, LayoutEventArgs layoutEventArgs) => false;
}

/// <summary>Layout engines able to compute the preferred size of their container.</summary>
internal interface ILayoutMeasurer
{
    Size GetPreferredSize(Control container, Size proposedSize);
}

public class ArrangedElementCollection : IEnumerable, ICollection
{
    internal ArrangedElementCollection() { }
    internal List<object> InnerList { get; } = [];
    public virtual int Count => InnerList.Count;
    public virtual bool IsReadOnly => false;
    public IEnumerator GetEnumerator() => InnerList.ToArray().GetEnumerator();
    public void CopyTo(Array array, int index) => ((ICollection)InnerList).CopyTo(array, index);
    bool ICollection.IsSynchronized => false;
    object ICollection.SyncRoot => this;
    internal object this[int index] => InnerList[index];
}

/// <summary>WinForms default layout: docking (in reverse z-order) followed by anchoring and auto-sizing.</summary>
public sealed class DefaultLayout : LayoutEngine, ILayoutMeasurer
{
    internal static readonly DefaultLayout Instance = new();

    public override bool Layout(object container, LayoutEventArgs args)
    {
        Control parent = (Control)container;
        Rectangle display = parent.DisplayRectangle;
        Rectangle remaining = display;
        Control[] children = parent.Controls.Cast<Control>().ToArray();

        // 1. Docking. WinForms docks from the bottom of the z-order (last index) to the top.
        for (int i = children.Length - 1; i >= 0; i--)
        {
            Control c = children[i];
            if (!c.VisibleSelf || c.Dock == DockStyle.None) continue;
            Size pref = c.AutoSize ? c.GetPreferredSize(new Size(remaining.Width, remaining.Height)) : c.Size;
            switch (c.Dock)
            {
                case DockStyle.Top:
                    {
                        int h = c.AutoSize ? pref.Height : c.Height;
                        c.SetBoundsByLayout(new Rectangle(remaining.X, remaining.Y, remaining.Width, h));
                        h = c.Height;
                        remaining.Y += h; remaining.Height = Math.Max(0, remaining.Height - h);
                        break;
                    }
                case DockStyle.Bottom:
                    {
                        int h = c.AutoSize ? pref.Height : c.Height;
                        c.SetBoundsByLayout(new Rectangle(remaining.X, remaining.Bottom - h, remaining.Width, h));
                        h = c.Height;
                        remaining.Height = Math.Max(0, remaining.Height - h);
                        break;
                    }
                case DockStyle.Left:
                    {
                        int w = c.AutoSize ? pref.Width : c.Width;
                        c.SetBoundsByLayout(new Rectangle(remaining.X, remaining.Y, w, remaining.Height));
                        w = c.Width;
                        remaining.X += w; remaining.Width = Math.Max(0, remaining.Width - w);
                        break;
                    }
                case DockStyle.Right:
                    {
                        int w = c.AutoSize ? pref.Width : c.Width;
                        c.SetBoundsByLayout(new Rectangle(remaining.Right - w, remaining.Y, w, remaining.Height));
                        w = c.Width;
                        remaining.Width = Math.Max(0, remaining.Width - w);
                        break;
                    }
                case DockStyle.Fill:
                    c.SetBoundsByLayout(remaining);
                    break;
            }
        }

        // 2. Anchoring (+ auto-size) of the remaining children, relative to the display rectangle.
        foreach (Control c in children)
        {
            if (c.Dock != DockStyle.None) continue;
            Rectangle b = c.Bounds;
            if (c.AutoSize)
            {
                Size pref = c.GetPreferredSize(Size.Empty);
                b.Size = c.AutoSizeModeInternal == AutoSizeMode.GrowAndShrink || c is Label or CheckBox or RadioButton or LinkLabel
                    ? pref
                    : new Size(Math.Max(b.Width, pref.Width), Math.Max(b.Height, pref.Height));
            }

            // Anchor distances are captured lazily, the first time the parent lays out the child
            // (equivalent to the .NET "AnchorLayoutV2" behaviour), so InitializeComponent ordering does not matter.
            AnchorInfo info = c._anchorInfo ??= new AnchorInfo(b.Left - display.Left, b.Top - display.Top, display.Right - b.Right, display.Bottom - b.Bottom);
            AnchorStyles a = c.Anchor;

            bool l = (a & AnchorStyles.Left) != 0, r = (a & AnchorStyles.Right) != 0;
            if (l && r) { b.X = display.Left + info.Left; b.Width = Math.Max(0, display.Right - info.Right - b.X); }
            else if (r) { b.X = display.Right - info.Right - b.Width; }
            else if (l) { b.X = display.Left + info.Left; }
            else
            {
                int total = info.Left + info.Right;
                b.X = display.Left + (total == 0 ? 0 : (int)Math.Round((display.Width - b.Width) * (info.Left / (double)total)));
            }

            bool t = (a & AnchorStyles.Top) != 0, bo = (a & AnchorStyles.Bottom) != 0;
            if (t && bo) { b.Y = display.Top + info.Top; b.Height = Math.Max(0, display.Bottom - info.Bottom - b.Y); }
            else if (bo) { b.Y = display.Bottom - info.Bottom - b.Height; }
            else if (t) { b.Y = display.Top + info.Top; }
            else
            {
                int total = info.Top + info.Bottom;
                b.Y = display.Top + (total == 0 ? 0 : (int)Math.Round((display.Height - b.Height) * (info.Top / (double)total)));
            }

            c.SetBoundsByLayout(b);
        }
        return false;
    }

    public Size GetPreferredSize(Control container, Size proposedSize)
    {
        // Preferred size of a container using the default layout: union of children + docked extents + padding.
        Padding p = container.Padding;
        int w = 0, h = 0, dockW = 0, dockH = 0;
        Control[] children = container.Controls.Cast<Control>().ToArray();
        for (int i = children.Length - 1; i >= 0; i--)
        {
            Control c = children[i];
            if (!c.VisibleSelf) continue;
            Size s = c.AutoSize ? c.GetPreferredSize(Size.Empty) : c.Size;
            switch (c.Dock)
            {
                case DockStyle.Top or DockStyle.Bottom: dockH += s.Height; w = Math.Max(w, s.Width + dockW); break;
                case DockStyle.Left or DockStyle.Right: dockW += s.Width; h = Math.Max(h, s.Height + dockH); break;
                case DockStyle.Fill: w = Math.Max(w, s.Width + dockW); h = Math.Max(h, s.Height + dockH); break;
                default:
                    w = Math.Max(w, c.Left - p.Left + s.Width + c.Margin.Right);
                    h = Math.Max(h, c.Top - p.Top + s.Height + c.Margin.Bottom);
                    break;
            }
        }
        w = Math.Max(w, dockW);
        h = Math.Max(h, dockH);
        return new Size(w + p.Horizontal, h + p.Vertical);
    }
}
