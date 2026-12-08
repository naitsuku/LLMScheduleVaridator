using System.Collections;
using System.ComponentModel;
using System.Windows.Forms.Layout;

namespace System.Windows.Forms;

public abstract class TableLayoutStyle
{
    private SizeType _sizeType = SizeType.AutoSize;
    internal float Value;
    public SizeType SizeType { get => _sizeType; set { _sizeType = value; Owner?.PerformLayout(); } }
    internal Control? Owner;
}

public class ColumnStyle : TableLayoutStyle
{
    public ColumnStyle() { }
    public ColumnStyle(SizeType sizeType) { SizeType = sizeType; }
    public ColumnStyle(SizeType sizeType, float width) { SizeType = sizeType; Value = width; }
    public float Width { get => Value; set { Value = value; Owner?.PerformLayout(); } }
}

public class RowStyle : TableLayoutStyle
{
    public RowStyle() { }
    public RowStyle(SizeType sizeType) { SizeType = sizeType; }
    public RowStyle(SizeType sizeType, float height) { SizeType = sizeType; Value = height; }
    public float Height { get => Value; set { Value = value; Owner?.PerformLayout(); } }
}

public abstract class TableLayoutStyleCollection : IList
{
    private readonly List<TableLayoutStyle> _items = [];
    internal TableLayoutStyleCollection(Control owner) { Owner = owner; }
    internal Control Owner { get; }
    public int Count => _items.Count;
    public TableLayoutStyle this[int index] { get => _items[index]; set { _items[index] = value; value.Owner = Owner; Owner.PerformLayout(); } }
    public int Add(TableLayoutStyle style) { style.Owner = Owner; _items.Add(style); Owner.PerformLayout(); return _items.Count - 1; }
    public void Insert(int index, TableLayoutStyle style) { style.Owner = Owner; _items.Insert(index, style); Owner.PerformLayout(); }
    public void Remove(TableLayoutStyle style) { _items.Remove(style); Owner.PerformLayout(); }
    public void RemoveAt(int index) { _items.RemoveAt(index); Owner.PerformLayout(); }
    public void Clear() { _items.Clear(); Owner.PerformLayout(); }
    public bool Contains(TableLayoutStyle style) => _items.Contains(style);
    public int IndexOf(TableLayoutStyle style) => _items.IndexOf(style);
    public IEnumerator GetEnumerator() => _items.GetEnumerator();
    int IList.Add(object? value) => Add((TableLayoutStyle)value!);
    bool IList.Contains(object? value) => value is TableLayoutStyle s && Contains(s);
    int IList.IndexOf(object? value) => value is TableLayoutStyle s ? IndexOf(s) : -1;
    void IList.Insert(int index, object? value) => Insert(index, (TableLayoutStyle)value!);
    void IList.Remove(object? value) { if (value is TableLayoutStyle s) Remove(s); }
    bool IList.IsFixedSize => false;
    bool IList.IsReadOnly => false;
    object? IList.this[int index] { get => this[index]; set => this[index] = (TableLayoutStyle)value!; }
    void ICollection.CopyTo(Array array, int index) => ((ICollection)_items).CopyTo(array, index);
    bool ICollection.IsSynchronized => false;
    object ICollection.SyncRoot => this;
    internal IEnumerable<TableLayoutStyle> Items => _items;
}

public class TableLayoutColumnStyleCollection : TableLayoutStyleCollection
{
    internal TableLayoutColumnStyleCollection(Control owner) : base(owner) { }
    public int Add(ColumnStyle columnStyle) => base.Add(columnStyle);
    public void Insert(int index, ColumnStyle columnStyle) => base.Insert(index, columnStyle);
    public void Remove(ColumnStyle columnStyle) => base.Remove(columnStyle);
    public bool Contains(ColumnStyle columnStyle) => base.Contains(columnStyle);
    public int IndexOf(ColumnStyle columnStyle) => base.IndexOf(columnStyle);
    public new ColumnStyle this[int index] { get => (ColumnStyle)base[index]; set => base[index] = value; }
}

public class TableLayoutRowStyleCollection : TableLayoutStyleCollection
{
    internal TableLayoutRowStyleCollection(Control owner) : base(owner) { }
    public int Add(RowStyle rowStyle) => base.Add(rowStyle);
    public void Insert(int index, RowStyle rowStyle) => base.Insert(index, rowStyle);
    public void Remove(RowStyle rowStyle) => base.Remove(rowStyle);
    public bool Contains(RowStyle rowStyle) => base.Contains(rowStyle);
    public int IndexOf(RowStyle rowStyle) => base.IndexOf(rowStyle);
    public new RowStyle this[int index] { get => (RowStyle)base[index]; set => base[index] = value; }
}

public struct TableLayoutPanelCellPosition : IEquatable<TableLayoutPanelCellPosition>
{
    public TableLayoutPanelCellPosition(int column, int row) { Column = column; Row = row; }
    public int Column { get; set; }
    public int Row { get; set; }
    public readonly bool Equals(TableLayoutPanelCellPosition o) => Column == o.Column && Row == o.Row;
    public override readonly bool Equals(object? obj) => obj is TableLayoutPanelCellPosition p && Equals(p);
    public override readonly int GetHashCode() => HashCode.Combine(Column, Row);
    public static bool operator ==(TableLayoutPanelCellPosition a, TableLayoutPanelCellPosition b) => a.Equals(b);
    public static bool operator !=(TableLayoutPanelCellPosition a, TableLayoutPanelCellPosition b) => !a.Equals(b);
}

public sealed class TableLayoutControlCollection : Control.ControlCollection
{
    public TableLayoutControlCollection(TableLayoutPanel container) : base(container) { Container = container; }
    public TableLayoutPanel Container { get; }
    public void Add(Control control, int column, int row)
    {
        Container.SetCellPositionCore(control, column, row);
        Add(control);
    }
}

public abstract class LayoutSettings
{
    public virtual LayoutEngine? LayoutEngine => null;
}

public sealed class TableLayoutSettings : LayoutSettings
{
    internal TableLayoutSettings(TableLayoutPanel owner) { Owner = owner; }
    internal TableLayoutPanel Owner { get; }
    public int ColumnCount { get => Owner.ColumnCount; set => Owner.ColumnCount = value; }
    public int RowCount { get => Owner.RowCount; set => Owner.RowCount = value; }
    public TableLayoutColumnStyleCollection ColumnStyles => Owner.ColumnStyles;
    public TableLayoutRowStyleCollection RowStyles => Owner.RowStyles;
}

[ProvideProperty("ColumnSpan", typeof(Control))]
[ProvideProperty("RowSpan", typeof(Control))]
[ProvideProperty("Row", typeof(Control))]
[ProvideProperty("Column", typeof(Control))]
[ProvideProperty("CellPosition", typeof(Control))]
public class TableLayoutPanel : Panel, IExtenderProvider
{
    private readonly Dictionary<Control, (int Col, int Row, int ColSpan, int RowSpan)> _cells = [];
    private int _columnCount;
    private int _rowCount;
    internal int[] _columnWidths = [];
    internal int[] _rowHeights = [];

    public TableLayoutPanel()
    {
        ColumnStyles = new TableLayoutColumnStyleCollection(this);
        RowStyles = new TableLayoutRowStyleCollection(this);
    }

    public override LayoutEngine LayoutEngine => TableLayout.Instance;
    public TableLayoutSettings LayoutSettings => new(this);
    public TableLayoutColumnStyleCollection ColumnStyles { get; }
    public TableLayoutRowStyleCollection RowStyles { get; }
    public int ColumnCount { get => _columnCount; set { _columnCount = value; PerformLayout(); } }
    public int RowCount { get => _rowCount; set { _rowCount = value; PerformLayout(); } }
    public TableLayoutPanelCellBorderStyle CellBorderStyle { get; set; }
    public TableLayoutPanelGrowStyle GrowStyle { get; set; } = TableLayoutPanelGrowStyle.AddRows;
    public new TableLayoutControlCollection Controls => (TableLayoutControlCollection)base.Controls;
    protected override ControlCollection CreateControlsInstance() => new TableLayoutControlCollection(this);
    public event TableLayoutCellPaintEventHandler? CellPaint;

    bool IExtenderProvider.CanExtend(object obj) => obj is Control c && c.Parent == this;

    private (int Col, int Row, int ColSpan, int RowSpan) Cell(Control c) => _cells.TryGetValue(c, out var v) ? v : (-1, -1, 1, 1);
    private void SetCell(Control c, (int, int, int, int) v) { _cells[c] = v; PerformLayout(c, "CellPosition"); }

    internal void SetCellPositionCore(Control c, int column, int row) { var v = Cell(c); _cells[c] = (column, row, v.ColSpan, v.RowSpan); }

    public int GetColumn(Control control) => Cell(control).Col;
    public void SetColumn(Control control, int column) { var v = Cell(control); SetCell(control, (column, v.Row, v.ColSpan, v.RowSpan)); }
    public int GetRow(Control control) => Cell(control).Row;
    public void SetRow(Control control, int row) { var v = Cell(control); SetCell(control, (v.Col, row, v.ColSpan, v.RowSpan)); }
    public int GetColumnSpan(Control control) => Cell(control).ColSpan;
    public void SetColumnSpan(Control control, int value) { var v = Cell(control); SetCell(control, (v.Col, v.Row, Math.Max(1, value), v.RowSpan)); }
    public int GetRowSpan(Control control) => Cell(control).RowSpan;
    public void SetRowSpan(Control control, int value) { var v = Cell(control); SetCell(control, (v.Col, v.Row, v.ColSpan, Math.Max(1, value))); }
    public TableLayoutPanelCellPosition GetCellPosition(Control control) { var v = Cell(control); return new(v.Col, v.Row); }
    public void SetCellPosition(Control control, TableLayoutPanelCellPosition position) { var v = Cell(control); SetCell(control, (position.Column, position.Row, v.ColSpan, v.RowSpan)); }
    public TableLayoutPanelCellPosition GetPositionFromControl(Control? control) => control is not null && _placed.TryGetValue(control, out var p) ? p : new(-1, -1);
    public Control? GetControlFromPosition(int column, int row) => _placed.FirstOrDefault(kv => kv.Value.Column == column && kv.Value.Row == row).Key;
    public int[] GetColumnWidths() => [.. _columnWidths];
    public int[] GetRowHeights() => [.. _rowHeights];

    internal readonly Dictionary<Control, TableLayoutPanelCellPosition> _placed = [];
    internal (int Col, int Row, int ColSpan, int RowSpan) CellOf(Control c) => Cell(c);

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        base.OnPaintBackground(e);
        if (CellPaint is null) return;
        int y = DisplayRectangle.Top;
        for (int r = 0; r < _rowHeights.Length; r++)
        {
            int x = DisplayRectangle.Left;
            for (int c = 0; c < _columnWidths.Length; c++)
            {
                CellPaint(this, new TableLayoutCellPaintEventArgs(e.Graphics, e.ClipRectangle, new Rectangle(x, y, _columnWidths[c], _rowHeights[r]), c, r));
                x += _columnWidths[c];
            }
            y += _rowHeights[r];
        }
    }
}

/// <summary>Layout engine reproducing TableLayoutPanel semantics (Absolute / Percent / AutoSize styles, spans, anchoring in cells).</summary>
internal sealed class TableLayout : LayoutEngine, ILayoutMeasurer
{
    public static readonly TableLayout Instance = new();

    private sealed record Item(Control Control, int Col, int Row, int ColSpan, int RowSpan);

    private static List<Item> Place(TableLayoutPanel t, out int cols, out int rows)
    {
        Control[] children = t.Controls.Cast<Control>().Where(c => c.VisibleSelf).ToArray();
        cols = Math.Max(1, t.ColumnCount);
        rows = Math.Max(0, t.RowCount);
        HashSet<(int, int)> occupied = [];
        List<Item> items = [];

        // Explicitly positioned controls first, then flow the rest into free cells (row-major).
        foreach (Control c in children)
        {
            var cell = t.CellOf(c);
            if (cell.Col >= 0 && cell.Row >= 0)
            {
                Mark(cell.Col, cell.Row, cell.ColSpan, cell.RowSpan);
                items.Add(new Item(c, cell.Col, cell.Row, cell.ColSpan, cell.RowSpan));
                cols = Math.Max(cols, cell.Col + cell.ColSpan);
            }
        }

        int nextCol = 0, nextRow = 0;
        foreach (Control c in children)
        {
            var cell = t.CellOf(c);
            if (cell.Col >= 0 && cell.Row >= 0) continue;
            int cs = Math.Min(cell.ColSpan, cols);
            if (cell.Row >= 0) { nextRow = cell.Row; nextCol = 0; }
            while (true)
            {
                if (nextCol + cs > cols) { nextCol = 0; nextRow++; }
                bool free = true;
                for (int i = 0; i < cs && free; i++) for (int j = 0; j < cell.RowSpan && free; j++) free = !occupied.Contains((nextCol + i, nextRow + j));
                if (free && (cell.Col < 0 || cell.Col == nextCol)) break;
                nextCol++;
            }
            Mark(nextCol, nextRow, cs, cell.RowSpan);
            items.Add(new Item(c, nextCol, nextRow, cs, cell.RowSpan));
            nextCol += cs;
        }

        foreach (Item i in items) rows = Math.Max(rows, i.Row + i.RowSpan);
        t._placed.Clear();
        foreach (Item i in items) t._placed[i.Control] = new(i.Col, i.Row);
        return items;

        void Mark(int c0, int r0, int cs, int rs) { for (int i = 0; i < cs; i++) for (int j = 0; j < rs; j++) occupied.Add((c0 + i, r0 + j)); }
    }

    private static Size ChildSize(Control c, Size proposed)
        => c.AutoSize || c.Dock == DockStyle.Fill || HasBothAnchors(c) && c.AutoSize ? c.GetPreferredSize(proposed) : c.Size;

    private static bool HasBothAnchors(Control c) => (c.Anchor & (AnchorStyles.Left | AnchorStyles.Right)) == (AnchorStyles.Left | AnchorStyles.Right);

    /// <summary>Content-based size for AutoSize tracks: auto-sized children report their preferred size, others their current size.</summary>
    private static Size Content(Control c, Size proposed) => c.AutoSize ? c.GetPreferredSize(proposed) : c.Size;

    private static int[] Solve(IList<TableLayoutStyle> styles, int count, int available, Func<int, int> contentOf, bool measuring)
    {
        int[] sizes = new int[count];
        float percentTotal = 0;
        int used = 0;
        for (int i = 0; i < count; i++)
        {
            TableLayoutStyle? s = i < styles.Count ? styles[i] : null;
            switch (s?.SizeType ?? SizeType.AutoSize)
            {
                case SizeType.Absolute: sizes[i] = (int)Math.Round(s!.Value); used += sizes[i]; break;
                case SizeType.AutoSize: sizes[i] = contentOf(i); used += sizes[i]; break;
                case SizeType.Percent: percentTotal += s!.Value; break;
            }
        }
        int remaining = Math.Max(0, available - used);
        for (int i = 0; i < count; i++)
        {
            TableLayoutStyle? s = i < styles.Count ? styles[i] : null;
            if (s?.SizeType != SizeType.Percent) continue;
            sizes[i] = measuring || available == int.MaxValue
                ? contentOf(i)
                : percentTotal <= 0 ? 0 : (int)Math.Floor(remaining * (s.Value / percentTotal));
        }
        // Rounding remainder goes to the last percent track.
        if (!measuring && available != int.MaxValue && percentTotal > 0)
        {
            int sum = sizes.Sum();
            int last = Enumerable.Range(0, count).LastOrDefault(i => i < styles.Count && styles[i].SizeType == SizeType.Percent, -1);
            if (last >= 0 && sum < available) sizes[last] += available - sum;
        }
        return sizes;
    }

    private static (int[] Cols, int[] Rows, List<Item> Items) Compute(TableLayoutPanel t, Rectangle display, bool measuring)
    {
        List<Item> items = Place(t, out int cols, out int rows);
        IList<TableLayoutStyle> colStyles = t.ColumnStyles.Items.ToList();
        IList<TableLayoutStyle> rowStyles = t.RowStyles.Items.ToList();

        int ColumnContent(int col) => items.Where(i => i.Col == col && i.ColSpan == 1)
            .Select(i => Content(i.Control, Size.Empty).Width + i.Control.Margin.Horizontal).DefaultIfEmpty(0).Max();
        int[] colWidths = Solve(colStyles, cols, measuring ? int.MaxValue : display.Width, ColumnContent, measuring);

        // Spanning children grow the last non-fixed column of their span when needed.
        foreach (Item i in items.Where(i => i.ColSpan > 1))
        {
            int need = Content(i.Control, Size.Empty).Width + i.Control.Margin.Horizontal;
            int have = Enumerable.Range(i.Col, Math.Min(i.ColSpan, cols - i.Col)).Sum(c => colWidths[c]);
            if (need > have)
            {
                int target = Enumerable.Range(i.Col, Math.Min(i.ColSpan, cols - i.Col)).LastOrDefault(c => c >= colStyles.Count || colStyles[c].SizeType == SizeType.AutoSize, -1);
                if (target >= 0 && (measuring || target >= colStyles.Count || colStyles[target].SizeType == SizeType.AutoSize)) colWidths[target] += need - have;
            }
        }

        int SpanWidth(Item i) => Enumerable.Range(i.Col, Math.Min(i.ColSpan, cols - i.Col)).Sum(c => colWidths[c]);
        int RowContent(int row) => items.Where(i => i.Row == row && i.RowSpan == 1)
            .Select(i => Content(i.Control, new Size(Math.Max(1, SpanWidth(i) - i.Control.Margin.Horizontal), 0)).Height + i.Control.Margin.Vertical).DefaultIfEmpty(0).Max();
        int[] rowHeights = Solve(rowStyles, rows, measuring ? int.MaxValue : display.Height, RowContent, measuring);
        foreach (Item i in items.Where(i => i.RowSpan > 1))
        {
            int need = Content(i.Control, Size.Empty).Height + i.Control.Margin.Vertical;
            int have = Enumerable.Range(i.Row, Math.Min(i.RowSpan, rows - i.Row)).Sum(r => rowHeights[r]);
            if (need > have)
            {
                int target = Enumerable.Range(i.Row, Math.Min(i.RowSpan, rows - i.Row)).LastOrDefault(r => r >= rowStyles.Count || rowStyles[r].SizeType == SizeType.AutoSize, -1);
                if (target >= 0) rowHeights[target] += need - have;
            }
        }
        return (colWidths, rowHeights, items);
    }

    public override bool Layout(object container, LayoutEventArgs args)
    {
        TableLayoutPanel t = (TableLayoutPanel)container;
        Rectangle display = t.DisplayRectangle;
        (int[] colWidths, int[] rowHeights, List<Item> items) = Compute(t, display, measuring: false);
        t._columnWidths = colWidths;
        t._rowHeights = rowHeights;

        int[] colX = new int[colWidths.Length + 1];
        colX[0] = display.Left;
        for (int i = 0; i < colWidths.Length; i++) colX[i + 1] = colX[i] + colWidths[i];
        int[] rowY = new int[rowHeights.Length + 1];
        rowY[0] = display.Top;
        for (int i = 0; i < rowHeights.Length; i++) rowY[i + 1] = rowY[i] + rowHeights[i];

        foreach (Item i in items)
        {
            Control c = i.Control;
            int c1 = Math.Min(i.Col + i.ColSpan, colWidths.Length), r1 = Math.Min(i.Row + i.RowSpan, rowHeights.Length);
            Rectangle cell = Rectangle.FromLTRB(colX[i.Col], rowY[i.Row], colX[c1], rowY[r1]);
            Padding m = c.Margin;
            Rectangle inner = Rectangle.FromLTRB(cell.Left + m.Left, cell.Top + m.Top, Math.Max(cell.Left + m.Left, cell.Right - m.Right), Math.Max(cell.Top + m.Top, cell.Bottom - m.Bottom));
            c.SetBoundsByLayout(PlaceInCell(c, inner));
        }
        return false;
    }

    internal static Rectangle PlaceInCell(Control c, Rectangle inner)
    {
        Size size = c.AutoSize ? c.GetPreferredSize(new Size(inner.Width, 0)) : c.Size;
        switch (c.Dock)
        {
            case DockStyle.Fill: return inner;
            case DockStyle.Top: return new Rectangle(inner.X, inner.Y, inner.Width, size.Height);
            case DockStyle.Bottom: return new Rectangle(inner.X, inner.Bottom - size.Height, inner.Width, size.Height);
            case DockStyle.Left: return new Rectangle(inner.X, inner.Y, size.Width, inner.Height);
            case DockStyle.Right: return new Rectangle(inner.Right - size.Width, inner.Y, size.Width, inner.Height);
        }
        AnchorStyles a = c.Anchor;
        bool l = (a & AnchorStyles.Left) != 0, r = (a & AnchorStyles.Right) != 0, t = (a & AnchorStyles.Top) != 0, b = (a & AnchorStyles.Bottom) != 0;
        int w = l && r ? inner.Width : Math.Min(size.Width, Math.Max(size.Width, 0));
        int h = t && b ? inner.Height : size.Height;
        int x = l && r ? inner.X : l ? inner.X : r ? inner.Right - w : inner.X + (inner.Width - w) / 2;
        int y = t && b ? inner.Y : t ? inner.Y : b ? inner.Bottom - h : inner.Y + (inner.Height - h) / 2;
        return new Rectangle(x, y, w, h);
    }

    public Size GetPreferredSize(Control container, Size proposedSize)
    {
        TableLayoutPanel t = (TableLayoutPanel)container;
        (int[] cols, int[] rows, _) = Compute(t, t.DisplayRectangle, measuring: true);
        Padding p = t.Padding;
        return new Size(cols.Sum() + p.Horizontal, rows.Sum() + p.Vertical);
    }
}
