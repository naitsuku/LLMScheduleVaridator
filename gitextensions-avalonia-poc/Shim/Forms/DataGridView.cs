using System.ComponentModel;

namespace System.Windows.Forms;

// DataGridView: object model + owner-drawn rendering with WinForms semantics for the parts GitExtensions uses:
// display-ordered columns, Fill columns, uniform-height virtual rows, CellFormatting/CellPainting, vertical and
// horizontal scrolling, full-row (multi) selection, hit testing and the cell mouse events.

public class DataGridViewCellStyle : ICloneable
{
    public DataGridViewCellStyle() { }
    public DataGridViewCellStyle(DataGridViewCellStyle dataGridViewCellStyle) { ApplyStyle(dataGridViewCellStyle); }
    public void ApplyStyle(DataGridViewCellStyle s)
    {
        if (s.Alignment != DataGridViewContentAlignment.NotSet) Alignment = s.Alignment;
        if (!s.BackColor.IsEmpty) BackColor = s.BackColor;
        if (!s.ForeColor.IsEmpty) ForeColor = s.ForeColor;
        if (!s.SelectionBackColor.IsEmpty) SelectionBackColor = s.SelectionBackColor;
        if (!s.SelectionForeColor.IsEmpty) SelectionForeColor = s.SelectionForeColor;
        if (s.Font is not null) Font = s.Font;
        if (!string.IsNullOrEmpty(s.Format)) Format = s.Format;
        if (s.FormatProvider is not null) FormatProvider = s.FormatProvider;
        if (s.NullValue is not null) NullValue = s.NullValue;
        if (s.Padding != Padding.Empty) Padding = s.Padding;
        if (s.WrapMode != DataGridViewTriState.NotSet) WrapMode = s.WrapMode;
    }
    public DataGridViewContentAlignment Alignment { get; set; }
    public Color BackColor { get; set; }
    public Color ForeColor { get; set; }
    public Color SelectionBackColor { get; set; }
    public Color SelectionForeColor { get; set; }
    public Font? Font { get; set; }
    public string Format { get; set; } = "";
    public IFormatProvider? FormatProvider { get; set; }
    public object? NullValue { get; set; }
    public Padding Padding { get; set; }
    public DataGridViewTriState WrapMode { get; set; }
    public object? Tag { get; set; }
    public virtual DataGridViewCellStyle Clone() => new(this);
    object ICloneable.Clone() => Clone();
}

public abstract class DataGridViewElement
{
    public DataGridView? DataGridView { get; internal set; }
    public virtual DataGridViewElementStates State { get; internal set; }
}

public abstract class DataGridViewBand : DataGridViewElement, ICloneable, IDisposable
{
    public int Index { get; internal set; } = -1;
    public virtual bool Visible { get; set; } = true;
    public virtual bool ReadOnly { get; set; }
    public virtual bool Frozen { get; set; }
    public virtual bool Selected { get; set; }
    public virtual DataGridViewTriState Resizable { get; set; }
    public virtual DataGridViewCellStyle DefaultCellStyle { get; set; } = new();
    public bool HasDefaultCellStyle => true;
    public object? Tag { get; set; }
    public virtual object Clone() => MemberwiseClone();
    public void Dispose() { }
}

public class DataGridViewColumn : DataGridViewBand, IComponent
{
    public DataGridViewColumn() { }
    public DataGridViewColumn(DataGridViewCell? cellTemplate) { CellTemplate = cellTemplate; }
    public string Name { get; set; } = "";
    public string HeaderText { get; set; } = "";
    public string DataPropertyName { get; set; } = "";
    public string? ToolTipText { get; set; }
    private int _width = 100;
    private bool _visible = true;
    public int Width
    {
        get => _width;
        set
        {
            value = Math.Max(MinimumWidth, value);
            if (_width == value) return;
            _width = value;
            DataGridView?.OnColumnWidthChangedInternal(this);
        }
    }
    public override bool Visible { get => _visible; set { if (_visible == value) return; _visible = value; DataGridView?.Changed(); } }
    public int MinimumWidth { get; set; } = 5;
    public float FillWeight { get; set; } = 100f;
    public int DisplayIndex { get; set { field = value; DataGridView?.Changed(); } } = -1;
    public bool Displayed => DataGridView?.IsColumnDisplayed(this) ?? false;
    public DataGridViewCellStyle InheritedStyle => DataGridView?.GetInheritedColumnStyle(this) ?? DefaultCellStyle;
    public int DividerWidth { get; set; }
    public DataGridViewAutoSizeColumnMode AutoSizeMode { get; set { field = value; DataGridView?.Changed(); } } = DataGridViewAutoSizeColumnMode.NotSet;
    public DataGridViewAutoSizeColumnMode InheritedAutoSizeMode => AutoSizeMode != DataGridViewAutoSizeColumnMode.NotSet ? AutoSizeMode
        : DataGridView is { } g && g.AutoSizeColumnsMode != DataGridViewAutoSizeColumnsMode.None ? (DataGridViewAutoSizeColumnMode)(int)g.AutoSizeColumnsMode : DataGridViewAutoSizeColumnMode.None;
    public DataGridViewColumnSortMode SortMode { get; set; }
    public virtual DataGridViewCell? CellTemplate { get; set; }
    public Type? ValueType { get; set; }
    public Type? CellType => CellTemplate?.GetType();
    public DataGridViewColumnHeaderCell HeaderCell { get; set; } = new();
    public ContextMenuStrip? ContextMenuStrip { get; set; }
    public bool IsDataBound => false;
    public ISite? Site { get; set; }
    public virtual int GetPreferredWidth(DataGridViewAutoSizeColumnMode autoSizeColumnMode, bool fixedHeight) => Width;
    public event EventHandler? Disposed;
}

public class DataGridViewTextBoxColumn : DataGridViewColumn
{
    public DataGridViewTextBoxColumn() : base(new DataGridViewTextBoxCell()) { }
    public int MaxInputLength { get; set; } = 32767;
}

public class DataGridViewCheckBoxColumn : DataGridViewColumn
{
    public DataGridViewCheckBoxColumn() : base(new DataGridViewCheckBoxCell()) { }
    public DataGridViewCheckBoxColumn(bool threeState) : this() { ThreeState = threeState; }
    public bool ThreeState { get; set; }
    public object? TrueValue { get; set; }
    public object? FalseValue { get; set; }
    public object? IndeterminateValue { get; set; }
    public FlatStyle FlatStyle { get; set; }
}

public class DataGridViewImageColumn : DataGridViewColumn
{
    public DataGridViewImageColumn() : base(new DataGridViewImageCell()) { }
    public DataGridViewImageCellLayout ImageLayout { get; set; }
    public Image? Image { get; set; }
}

public class DataGridViewButtonColumn : DataGridViewColumn
{
    public DataGridViewButtonColumn() : base(new DataGridViewButtonCell()) { }
    public string? Text { get; set; }
    public bool UseColumnTextForButtonValue { get; set; }
    public FlatStyle FlatStyle { get; set; }
}

public class DataGridViewComboBoxColumn : DataGridViewColumn
{
    public DataGridViewComboBoxColumn() : base(new DataGridViewComboBoxCell()) { }
    public ObjectItemCollection Items { get; } = new();
    public object? DataSource { get; set; }
    public string DisplayMember { get; set; } = "";
    public string ValueMember { get; set; } = "";
    public DataGridViewComboBoxDisplayStyle DisplayStyle { get; set; }
    public FlatStyle FlatStyle { get; set; }
}

public abstract class DataGridViewCell : DataGridViewElement, ICloneable, IDisposable
{
    public int ColumnIndex { get; internal set; } = -1;
    public int RowIndex => OwningRow?.Index ?? -1;
    public DataGridViewRow? OwningRow { get; internal set; }
    public DataGridViewColumn? OwningColumn => ColumnIndex >= 0 ? DataGridView?.Columns[ColumnIndex] : null;
    public virtual object? Value { get; set; }
    public virtual object? FormattedValue => DataGridView is { } g && RowIndex >= 0 ? g.GetFormattedValue(ColumnIndex, RowIndex, out _, out _) : Value;
    public virtual Type? ValueType { get; set; }
    public virtual Type? FormattedValueType => typeof(string);
    public DataGridViewCellStyle Style { get; set; } = new();
    public DataGridViewCellStyle InheritedStyle => DataGridView is { } g && RowIndex >= 0 ? g.GetInheritedCellStyle(ColumnIndex, RowIndex) : Style;
    public bool HasStyle => true;
    public string ToolTipText { get; set; } = "";
    public object? Tag { get; set; }
    public virtual bool ReadOnly { get; set; }
    public virtual bool Selected { get => OwningRow?.Selected ?? false; set { if (OwningRow is { } r) r.Selected = value; } }
    public bool Visible => (OwningRow?.Visible ?? true) && (OwningColumn?.Visible ?? true);
    public bool Displayed => OwningRow?.Displayed is true && OwningColumn?.Displayed is true;
    public bool Frozen => false;
    public bool IsInEditMode => false;
    public Rectangle ContentBounds => Rectangle.Empty;
    public Size Size => Size.Empty;
    public Size PreferredSize => Size.Empty;
    public ContextMenuStrip? ContextMenuStrip { get; set; }
    public AccessibleObject AccessibilityObject => new();
    public virtual object Clone() => MemberwiseClone();
    public void Dispose() { }
    public virtual object? ParseFormattedValue(object? formattedValue, DataGridViewCellStyle cellStyle, TypeConverter? formattedValueTypeConverter, TypeConverter? valueTypeConverter) => formattedValue;
    protected virtual void Paint(Graphics graphics, Rectangle clipBounds, Rectangle cellBounds, int rowIndex, DataGridViewElementStates cellState, object? value, object? formattedValue, string? errorText, DataGridViewCellStyle cellStyle, DataGridViewAdvancedBorderStyle advancedBorderStyle, DataGridViewPaintParts paintParts) { }
    protected virtual AccessibleObject CreateAccessibilityInstance() => new();
    public virtual Rectangle GetContentBounds(int rowIndex) => Rectangle.Empty;
    protected virtual void OnMouseClick(DataGridViewCellMouseEventArgs e) { }
    protected virtual void OnMouseDown(DataGridViewCellMouseEventArgs e) { }
    protected virtual void OnMouseUp(DataGridViewCellMouseEventArgs e) { }
    protected virtual void OnClick(DataGridViewCellEventArgs e) { }
    internal void RaiseMouseClick(DataGridViewCellMouseEventArgs e) => OnMouseClick(e);
}

public class DataGridViewTextBoxCell : DataGridViewCell { public int MaxInputLength { get; set; } = 32767; }
public class DataGridViewCheckBoxCell : DataGridViewCell
{
    public DataGridViewCheckBoxCell() { }
    public DataGridViewCheckBoxCell(bool threeState) { ThreeState = threeState; }
    public bool ThreeState { get; set; }
    public object? TrueValue { get; set; }
    public object? FalseValue { get; set; }
    public object? EditingCellFormattedValue { get; set; }
}
public class DataGridViewImageCell : DataGridViewCell { }
public class DataGridViewButtonCell : DataGridViewCell { }
public class DataGridViewComboBoxCell : DataGridViewCell { }
public class DataGridViewHeaderCell : DataGridViewCell { }
public class DataGridViewColumnHeaderCell : DataGridViewHeaderCell { public SortOrder SortGlyphDirection { get; set; } }
public class DataGridViewRowHeaderCell : DataGridViewHeaderCell { }
public class DataGridViewCheckBoxHeaderCell : DataGridViewColumnHeaderCell { }
public class DataGridViewTextBoxCellUnnamedAccessibleObject : AccessibleObject { }
public class DataGridViewTextBoxCellAccessibleObject : AccessibleObject
{
    public DataGridViewTextBoxCellAccessibleObject() { }
    public DataGridViewTextBoxCellAccessibleObject(DataGridViewCell? owner) { Owner = owner; }
    public DataGridViewCell? Owner { get; }
}

public class DataGridViewRow : DataGridViewBand
{
    public DataGridViewCellCollection Cells { get; }
    public DataGridViewRow() { Cells = new DataGridViewCellCollection(this); }
    public int Height { get; set { field = value; DataGridView?.Changed(); } } = 22;
    private bool _selected;
    public override bool Selected
    {
        get => _selected;
        set
        {
            if (_selected == value) return;
            _selected = value;
            DataGridView?.OnRowSelectedChanged(this);
        }
    }
    internal void SetSelectedSilently(bool value) => _selected = value;
    public bool Displayed => DataGridView?.IsRowDisplayed(Index) ?? false;
    public int MinimumHeight { get; set; } = 3;
    public object? DataBoundItem { get; internal set; }
    public string ErrorText { get; set; } = "";
    public DataGridViewRowHeaderCell HeaderCell { get; set; } = new();
    public bool IsNewRow => false;
    public ContextMenuStrip? ContextMenuStrip { get; set; }
    public DataGridViewCellStyle InheritedStyle => DataGridView?.GetInheritedRowStyle(Index) ?? DefaultCellStyle;
    public void CreateCells(DataGridView dataGridView)
    {
        Cells.Clear();
        foreach (DataGridViewColumn c in dataGridView.Columns) Cells.Add((DataGridViewCell)(c.CellTemplate?.Clone() ?? new DataGridViewTextBoxCell()));
    }
    public void CreateCells(DataGridView dataGridView, params object?[] values)
    {
        CreateCells(dataGridView);
        SetValues(values);
    }
    public bool SetValues(params object?[] values) { for (int i = 0; i < values.Length && i < Cells.Count; i++) Cells[i].Value = values[i]; return true; }
    public virtual DataGridViewElementStates GetState(int rowIndex)
        => (Visible ? DataGridViewElementStates.Visible : 0) | (Selected ? DataGridViewElementStates.Selected : 0) | (Displayed ? DataGridViewElementStates.Displayed : 0) | (ReadOnly ? DataGridViewElementStates.ReadOnly : 0);
}

public class DataGridViewCellCollection : List<DataGridViewCell>
{
    private readonly DataGridViewRow _row;
    public DataGridViewCellCollection(DataGridViewRow row) { _row = row; }
    public new void Add(DataGridViewCell cell) { cell.OwningRow = _row; cell.ColumnIndex = Count; cell.DataGridView = _row.DataGridView; base.Add(cell); }
    public void AddRange(params DataGridViewCell[] cells) { foreach (DataGridViewCell c in cells) Add(c); }
    public DataGridViewCell this[string columnName] => this.First(c => c.OwningColumn?.Name == columnName);
}

public class DataGridViewColumnCollection : List<DataGridViewColumn>
{
    private readonly DataGridView _owner;
    public DataGridViewColumnCollection(DataGridView owner) { _owner = owner; }
    public new int Add(DataGridViewColumn column)
    {
        column.Index = Count;
        if (column.DisplayIndex < 0 || column.DisplayIndex > Count) column.DisplayIndex = Count;
        column.DataGridView = _owner;
        base.Add(column);
        foreach (DataGridViewRow r in _owner.Rows) { DataGridViewCell c = (DataGridViewCell)(column.CellTemplate?.Clone() ?? new DataGridViewTextBoxCell()); r.Cells.Add(c); c.DataGridView = _owner; }
        _owner.Changed();
        return column.Index;
    }
    public new void Remove(DataGridViewColumn column) => RemoveAt(column.Index);
    public new void RemoveAt(int index)
    {
        base.RemoveAt(index);
        for (int i = 0; i < Count; i++) this[i].Index = i;
        foreach (DataGridViewRow r in _owner.Rows) if (index < r.Cells.Count) r.Cells.RemoveAt(index);
        _owner.Changed();
    }
    public int Add(string columnName, string headerText) => Add(new DataGridViewTextBoxColumn { Name = columnName, HeaderText = headerText });
    public new void AddRange(IEnumerable<DataGridViewColumn> columns) { foreach (DataGridViewColumn c in columns) Add(c); }
    public void AddRange(params DataGridViewColumn[] columns) { foreach (DataGridViewColumn c in columns) Add(c); }
    public DataGridViewColumn? this[string columnName] => this.FirstOrDefault(c => c.Name == columnName);
    public bool Contains(string columnName) => this[columnName] is not null;
    private static bool Matches(DataGridViewColumn c, DataGridViewElementStates include, DataGridViewElementStates exclude = 0)
    {
        DataGridViewElementStates st = (c.Visible ? DataGridViewElementStates.Visible : 0) | (c.Frozen ? DataGridViewElementStates.Frozen : 0)
            | (c.Resizable != DataGridViewTriState.False ? DataGridViewElementStates.Resizable : 0) | (c.ReadOnly ? DataGridViewElementStates.ReadOnly : 0)
            | (c.Displayed ? DataGridViewElementStates.Displayed : 0);
        return (st & include) == include && (st & exclude) == 0;
    }
    internal IEnumerable<DataGridViewColumn> InDisplayOrder => this.OrderBy(c => c.DisplayIndex).ThenBy(c => c.Index);
    public int GetColumnCount(DataGridViewElementStates includeFilter) => this.Count(c => Matches(c, includeFilter));
    public int GetColumnsWidth(DataGridViewElementStates includeFilter) => this.Where(c => Matches(c, includeFilter)).Sum(c => c.Width);
    public DataGridViewColumn? GetFirstColumn(DataGridViewElementStates includeFilter) => InDisplayOrder.FirstOrDefault(c => Matches(c, includeFilter));
    public DataGridViewColumn? GetFirstColumn(DataGridViewElementStates includeFilter, DataGridViewElementStates excludeFilter) => InDisplayOrder.FirstOrDefault(c => Matches(c, includeFilter, excludeFilter));
    public DataGridViewColumn? GetLastColumn(DataGridViewElementStates includeFilter, DataGridViewElementStates excludeFilter) => InDisplayOrder.LastOrDefault(c => Matches(c, includeFilter, excludeFilter));
    public DataGridViewColumn? GetNextColumn(DataGridViewColumn dataGridViewColumnStart, DataGridViewElementStates includeFilter, DataGridViewElementStates excludeFilter) => InDisplayOrder.SkipWhile(c => c != dataGridViewColumnStart).Skip(1).FirstOrDefault(c => Matches(c, includeFilter, excludeFilter));
    public DataGridViewColumn? GetPreviousColumn(DataGridViewColumn dataGridViewColumnStart, DataGridViewElementStates includeFilter, DataGridViewElementStates excludeFilter) => InDisplayOrder.TakeWhile(c => c != dataGridViewColumnStart).LastOrDefault(c => Matches(c, includeFilter, excludeFilter));
    public new void Clear() { base.Clear(); _owner.Changed(); }
}

public class DataGridViewRowCollection : List<DataGridViewRow>
{
    private readonly DataGridView _owner;
    public DataGridViewRowCollection(DataGridView owner) { _owner = owner; }
    public event CollectionChangeEventHandler? CollectionChanged;
    private void Raise(CollectionChangeAction action, object? element) => CollectionChanged?.Invoke(this, new CollectionChangeEventArgs(action, element));
    private void Attach(DataGridViewRow row) { row.Index = Count; row.DataGridView = _owner; foreach (DataGridViewCell c in row.Cells) c.DataGridView = _owner; base.Add(row); }
    public new int Add(DataGridViewRow row) { Attach(row); _owner.Changed(); _owner.OnRowsAddedInternal(row.Index, 1); Raise(CollectionChangeAction.Add, row); return row.Index; }
    internal DataGridViewRow CreateRow() { DataGridViewRow r = new() { Height = _owner.RowTemplate.Height }; r.CreateCells(_owner); return r; }
    /// <summary>Bulk resize used by RowCount (virtual mode grids with many rows).</summary>
    internal void SetCount(int count)
    {
        int old = Count;
        if (count > old)
        {
            EnsureCapacity(count);
            for (int i = old; i < count; i++) Attach(CreateRow());
            _owner.Changed();
            _owner.OnRowsAddedInternal(old, count - old);
            Raise(CollectionChangeAction.Refresh, null);
        }
        else if (count < old)
        {
            for (int i = count; i < old; i++) { if (this[i].Selected) _owner.ForgetSelected(this[i]); this[i].DataGridView = null; }
            RemoveRange(count, old - count);
            _owner.Changed();
            _owner.OnRowsRemovedInternal(count, old - count);
            Raise(CollectionChangeAction.Refresh, null);
        }
    }
    public int Add() => Add(CreateRow());
    public int Add(int count) { int last = -1; for (int i = 0; i < count; i++) last = Add(); return last; }
    public int Add(params object?[] values) { DataGridViewRow r = new(); r.CreateCells(_owner, values); return Add(r); }
    public void AddRange(params DataGridViewRow[] rows) { foreach (DataGridViewRow r in rows) Add(r); }
    public new void Clear() { SetCount(0); }
    public new void RemoveAt(int index) { DataGridViewRow r = this[index]; if (r.Selected) _owner.ForgetSelected(r); base.RemoveAt(index); for (int i = index; i < Count; i++) this[i].Index = i; _owner.Changed(); _owner.OnRowsRemovedInternal(index, 1); Raise(CollectionChangeAction.Remove, r); }
    public void Insert(int rowIndex, params object?[] values) { DataGridViewRow r = CreateRow(); r.SetValues(values); Insert(rowIndex, r); }
    public new void Insert(int rowIndex, DataGridViewRow row) { row.DataGridView = _owner; foreach (DataGridViewCell c in row.Cells) c.DataGridView = _owner; base.Insert(rowIndex, row); for (int i = rowIndex; i < Count; i++) this[i].Index = i; _owner.Changed(); _owner.OnRowsAddedInternal(rowIndex, 1); }
    public new void Remove(DataGridViewRow row) { if (row.Index >= 0) RemoveAt(row.Index); }
    public int GetRowCount(DataGridViewElementStates includeFilter) => includeFilter.HasFlag(DataGridViewElementStates.Selected) ? _owner.SelectedRowCount : Count;
    public int GetFirstRow(DataGridViewElementStates includeFilter) => Count > 0 ? 0 : -1;
    public int GetLastRow(DataGridViewElementStates includeFilter) => Count - 1;
    public int GetNextRow(int indexStart, DataGridViewElementStates includeFilter) => indexStart + 1 < Count ? indexStart + 1 : -1;
    public int GetPreviousRow(int indexStart, DataGridViewElementStates includeFilter) => indexStart - 1;
    public DataGridViewElementStates GetRowState(int rowIndex) => this[rowIndex].GetState(rowIndex);
    public int GetRowsHeight(DataGridViewElementStates includeFilter) => this.Sum(r => r.Height);
    public DataGridViewRow SharedRow(int rowIndex) => this[rowIndex];
}

public class DataGridViewSelectedRowCollection : List<DataGridViewRow> { }
public class DataGridViewSelectedCellCollection : List<DataGridViewCell> { }
public class DataGridViewSelectedColumnCollection : List<DataGridViewColumn> { }

public class DataGridViewAdvancedBorderStyle
{
    public DataGridViewAdvancedCellBorderStyle All { get; set; }
    public DataGridViewAdvancedCellBorderStyle Left { get; set; }
    public DataGridViewAdvancedCellBorderStyle Right { get; set; }
    public DataGridViewAdvancedCellBorderStyle Top { get; set; }
    public DataGridViewAdvancedCellBorderStyle Bottom { get; set; }
}

public class DataGridViewCellEventArgs : EventArgs
{
    public DataGridViewCellEventArgs(int columnIndex, int rowIndex) { ColumnIndex = columnIndex; RowIndex = rowIndex; }
    public int ColumnIndex { get; }
    public int RowIndex { get; }
}
public delegate void DataGridViewCellEventHandler(object? sender, DataGridViewCellEventArgs e);
public class DataGridViewCellMouseEventArgs : MouseEventArgs
{
    public DataGridViewCellMouseEventArgs(int columnIndex, int rowIndex, int localX, int localY, MouseEventArgs e) : base(e.Button, e.Clicks, localX, localY, e.Delta) { ColumnIndex = columnIndex; RowIndex = rowIndex; }
    public int ColumnIndex { get; }
    public int RowIndex { get; }
}
public delegate void DataGridViewCellMouseEventHandler(object? sender, DataGridViewCellMouseEventArgs e);
public class DataGridViewCellPaintingEventArgs : HandledEventArgs
{
    public DataGridViewCellPaintingEventArgs(DataGridView dataGridView, Graphics graphics, Rectangle clipBounds, Rectangle cellBounds, int rowIndex, int columnIndex, DataGridViewElementStates cellState, object? value, object? formattedValue, string? errorText, DataGridViewCellStyle cellStyle, DataGridViewAdvancedBorderStyle? advancedBorderStyle, DataGridViewPaintParts paintParts)
    { Graphics = graphics; ClipBounds = clipBounds; CellBounds = cellBounds; RowIndex = rowIndex; ColumnIndex = columnIndex; State = cellState; Value = value; FormattedValue = formattedValue; ErrorText = errorText; CellStyle = cellStyle; AdvancedBorderStyle = advancedBorderStyle; PaintParts = paintParts; }
    public Graphics Graphics { get; }
    public Rectangle ClipBounds { get; }
    public Rectangle CellBounds { get; }
    public int RowIndex { get; }
    public int ColumnIndex { get; }
    public DataGridViewElementStates State { get; }
    public object? Value { get; }
    public object? FormattedValue { get; }
    public string? ErrorText { get; }
    public DataGridViewCellStyle CellStyle { get; }
    public DataGridViewAdvancedBorderStyle? AdvancedBorderStyle { get; }
    public DataGridViewPaintParts PaintParts { get; }
    internal DataGridView? Owner { get; init; }
    private bool IsSelected => State.HasFlag(DataGridViewElementStates.Selected);
    public void Paint(Rectangle clipBounds, DataGridViewPaintParts paintParts)
    {
        if (paintParts.HasFlag(DataGridViewPaintParts.Background)) PaintBackground(clipBounds, paintParts.HasFlag(DataGridViewPaintParts.SelectionBackground));
        if (paintParts.HasFlag(DataGridViewPaintParts.ContentForeground)) PaintContent(clipBounds);
    }
    public void PaintBackground(Rectangle clipBounds, bool cellsPaintSelectionBackground)
    {
        Color c = cellsPaintSelectionBackground && IsSelected ? (CellStyle.SelectionBackColor.IsEmpty ? SystemColors.Highlight : CellStyle.SelectionBackColor) : (CellStyle.BackColor.IsEmpty ? SystemColors.Window : CellStyle.BackColor);
        Graphics.FillRectangle(new SolidBrush(c), CellBounds);
    }
    public void PaintContent(Rectangle clipBounds) => DataGridView.PaintCellContent(Graphics, CellBounds, Owner?.GetCellForPaint(ColumnIndex, RowIndex), FormattedValue, CellStyle, IsSelected);
}
public delegate void DataGridViewCellPaintingEventHandler(object? sender, DataGridViewCellPaintingEventArgs e);
public class DataGridViewCellFormattingEventArgs : ConvertEventArgs
{
    public DataGridViewCellFormattingEventArgs(int columnIndex, int rowIndex, object? value, Type? desiredType, DataGridViewCellStyle? cellStyle) : base(value, desiredType) { ColumnIndex = columnIndex; RowIndex = rowIndex; CellStyle = cellStyle; }
    public int ColumnIndex { get; }
    public int RowIndex { get; }
    public DataGridViewCellStyle? CellStyle { get; set; }
    public bool FormattingApplied { get; set; }
}
public delegate void DataGridViewCellFormattingEventHandler(object? sender, DataGridViewCellFormattingEventArgs e);
public class DataGridViewColumnEventArgs : EventArgs { public DataGridViewColumnEventArgs(DataGridViewColumn column) { Column = column; } public DataGridViewColumn Column { get; } }
public delegate void DataGridViewColumnEventHandler(object? sender, DataGridViewColumnEventArgs e);
public class DataGridViewDataErrorEventArgs : DataGridViewCellCancelEventArgs
{
    public DataGridViewDataErrorEventArgs(Exception? exception, int columnIndex, int rowIndex, DataGridViewDataErrorContexts context) : base(columnIndex, rowIndex) { Exception = exception; Context = context; }
    public Exception? Exception { get; }
    public DataGridViewDataErrorContexts Context { get; }
    public bool ThrowException { get; set; }
}
public delegate void DataGridViewDataErrorEventHandler(object? sender, DataGridViewDataErrorEventArgs e);
public class DataGridViewCellCancelEventArgs : CancelEventArgs
{
    public DataGridViewCellCancelEventArgs(int columnIndex, int rowIndex) { ColumnIndex = columnIndex; RowIndex = rowIndex; }
    public int ColumnIndex { get; }
    public int RowIndex { get; }
}
public delegate void DataGridViewCellCancelEventHandler(object? sender, DataGridViewCellCancelEventArgs e);
public class DataGridViewBindingCompleteEventArgs : EventArgs { public DataGridViewBindingCompleteEventArgs(ListChangedType listChangedType) { ListChangedType = listChangedType; } public ListChangedType ListChangedType { get; } }
public delegate void DataGridViewBindingCompleteEventHandler(object? sender, DataGridViewBindingCompleteEventArgs e);
public class DataGridViewRowEventArgs : EventArgs { public DataGridViewRowEventArgs(DataGridViewRow row) { Row = row; } public DataGridViewRow Row { get; } }
public delegate void DataGridViewRowEventHandler(object? sender, DataGridViewRowEventArgs e);
public class DataGridViewRowsAddedEventArgs : EventArgs { public DataGridViewRowsAddedEventArgs(int rowIndex, int rowCount) { RowIndex = rowIndex; RowCount = rowCount; } public int RowIndex { get; } public int RowCount { get; } }
public delegate void DataGridViewRowsAddedEventHandler(object? sender, DataGridViewRowsAddedEventArgs e);
public class DataGridViewCellValueEventArgs : EventArgs { public DataGridViewCellValueEventArgs(int columnIndex, int rowIndex) { ColumnIndex = columnIndex; RowIndex = rowIndex; } public int ColumnIndex { get; } public int RowIndex { get; } public object? Value { get; set; } }
public delegate void DataGridViewCellValueEventHandler(object? sender, DataGridViewCellValueEventArgs e);
public class DataGridViewEditingControlShowingEventArgs : EventArgs { public DataGridViewEditingControlShowingEventArgs(Control control, DataGridViewCellStyle cellStyle) { Control = control; CellStyle = cellStyle; } public Control Control { get; } public DataGridViewCellStyle CellStyle { get; set; } }
public delegate void DataGridViewEditingControlShowingEventHandler(object? sender, DataGridViewEditingControlShowingEventArgs e);

public class DataGridView : Control, ISupportInitialize
{
    private readonly VScrollBar _vScroll;
    private readonly HScrollBar _hScroll;
    private int _firstRow;
    private int _hOffset;
    private DataGridViewCell? _currentCell;
    private int _anchorRow = -1;
    private readonly List<DataGridViewRow> _selectionOrder = [];
    private int _selectionBatch;
    private bool _selectionDirty;
    private (int Col, int Row) _hover = (-1, -1);
    private (int Col, int Row) _mouseDownCell = (-1, -1);
    private DataGridViewColumn? _resizingColumn;
    private int _resizeStartX, _resizeStartWidth;
    private bool _inLayout;

    public DataGridView()
    {
        Columns = new DataGridViewColumnCollection(this);
        Rows = new DataGridViewRowCollection(this);
        BackgroundColor = SystemColors.AppWorkspace;
        _vScroll = new VScrollBar { Visible = false, TabStop = false };
        _hScroll = new HScrollBar { Visible = false, TabStop = false };
        _vScroll.Scroll += (_, e) => SetFirstRow(e.NewValue, ScrollEventType.ThumbTrack);
        _hScroll.Scroll += (_, e) => SetHorizontalOffset(e.NewValue, ScrollEventType.ThumbTrack);
        Controls.Add(_vScroll);
        Controls.Add(_hScroll);
        SetStyle(ControlStyles.Selectable, true);
    }

    internal override void OnNativeCreated()
    {
        base.OnNativeCreated();
        _native!.Focusable = true;
    }

    protected override Size DefaultSize => new(240, 150);
    protected ScrollBar VerticalScrollBar => _vScroll;
    protected ScrollBar HorizontalScrollBar => _hScroll;
    public DataGridViewColumnCollection Columns { get; }
    public DataGridViewRowCollection Rows { get; }
    public int RowCount { get => Rows.Count; set => Rows.SetCount(Math.Max(0, value)); }
    public int ColumnCount { get => Columns.Count; set { while (Columns.Count < value) Columns.Add(new DataGridViewTextBoxColumn()); while (Columns.Count > value) Columns.RemoveAt(Columns.Count - 1); } }
    public object? DataSource { get; set { field = value; OnDataSourceChanged(EventArgs.Empty); } }
    public string DataMember { get; set; } = "";
    public bool AutoGenerateColumns { get; set; } = true;
    public bool AllowUserToAddRows { get; set; } = true;
    public bool AllowUserToDeleteRows { get; set; } = true;
    public bool AllowUserToResizeRows { get; set; } = true;
    public bool AllowUserToResizeColumns { get; set; } = true;
    public bool AllowUserToOrderColumns { get; set; }
    public bool ReadOnly { get; set; }
    public bool MultiSelect { get; set; } = true;
    public bool RowHeadersVisible { get; set { field = value; Changed(); } } = true;
    public bool ColumnHeadersVisible { get; set { field = value; Changed(); } } = true;
    public int RowHeadersWidth { get; set { field = value; Changed(); } } = 41;
    public int ColumnHeadersHeight { get; set { field = value; Changed(); } } = 23;
    public bool StandardTab { get; set; }
    public bool ShowCellToolTips { get; set; } = true;
    public bool ShowCellErrors { get; set; }
    public bool ShowRowErrors { get; set; }
    public bool ShowEditingIcon { get; set; }
    public bool VirtualMode { get; set; }
    public bool EnableHeadersVisualStyles { get; set; } = true;
    public Color BackgroundColor { get; set { field = value; Invalidate(); } }
    public Color GridColor { get; set; } = SystemColors.ControlDark;
    public BorderStyle BorderStyle { get; set { field = value; Changed(); } } = BorderStyle.FixedSingle;
    public DataGridViewCellBorderStyle CellBorderStyle { get; set; } = DataGridViewCellBorderStyle.Single;
    public DataGridViewHeaderBorderStyle ColumnHeadersBorderStyle { get; set; }
    public DataGridViewHeaderBorderStyle RowHeadersBorderStyle { get; set; }
    public DataGridViewSelectionMode SelectionMode { get; set; } = DataGridViewSelectionMode.RowHeaderSelect;
    public DataGridViewEditMode EditMode { get; set; }
    public DataGridViewAutoSizeColumnsMode AutoSizeColumnsMode { get; set { field = value; Changed(); } } = DataGridViewAutoSizeColumnsMode.None;
    public DataGridViewAutoSizeRowsMode AutoSizeRowsMode { get; set; }
    public DataGridViewColumnHeadersHeightSizeMode ColumnHeadersHeightSizeMode { get; set; }
    public DataGridViewRowHeadersWidthSizeMode RowHeadersWidthSizeMode { get; set; }
    public DataGridViewCellStyle DefaultCellStyle { get; set; } = new();
    public DataGridViewCellStyle ColumnHeadersDefaultCellStyle { get; set; } = new();
    public DataGridViewCellStyle RowHeadersDefaultCellStyle { get; set; } = new();
    public DataGridViewCellStyle RowsDefaultCellStyle { get; set; } = new();
    public DataGridViewCellStyle AlternatingRowsDefaultCellStyle { get; set; } = new();
    public DataGridViewRow RowTemplate { get; set; } = new();
    public ScrollBars ScrollBars { get; set { field = value; Changed(); } } = ScrollBars.Both;
    public DataGridViewSelectedCellCollection SelectedCells { get { DataGridViewSelectedCellCollection c = []; foreach (DataGridViewRow r in SelectedRows) c.AddRange(r.Cells); return c; } }
    public DataGridViewSelectedColumnCollection SelectedColumns => [];
    public DataGridViewColumn? SortedColumn { get; private set; }
    public SortOrder SortOrder { get; private set; }
    public bool IsCurrentCellInEditMode => false;
    public bool IsCurrentCellDirty => false;
    public bool IsCurrentRowDirty => false;
    public Control? EditingControl => null;
    public Panel EditingPanel { get; } = new();
    public DataGridViewCell this[int columnIndex, int rowIndex] { get => Rows[rowIndex].Cells[columnIndex]; set => Rows[rowIndex].Cells[columnIndex] = value; }
    public DataGridViewCell this[string columnName, int rowIndex] => Rows[rowIndex].Cells[Columns[columnName]!.Index];
    public DataGridViewCell? FirstDisplayedCell { get => RowCount > 0 && DisplayedColumns.FirstOrDefault() is { } c ? Rows[_firstRow].Cells[c.Index] : null; set { if (value is not null) FirstDisplayedScrollingRowIndex = value.RowIndex; } }
    public int NewRowIndex => -1;

    // ---- geometry ----------------------------------------------------------------------------------------

    private int BorderWidth => BorderStyle == BorderStyle.None ? 0 : 1;
    private int HeaderHeight => ColumnHeadersVisible ? ColumnHeadersHeight : 0;
    private int RowHeaderWidth => RowHeadersVisible ? RowHeadersWidth : 0;
    private int UniformRowHeight => Rows.Count > 0 ? Math.Max(1, Rows[0].Height) : Math.Max(1, RowTemplate.Height);

    /// <summary>Area that shows cells (excludes border, headers and scroll bars).</summary>
    private Rectangle DataArea
    {
        get
        {
            int b = BorderWidth;
            int right = Width - b - (_vScroll.Visible ? _vScroll.Width : 0);
            int bottom = Height - b - (_hScroll.Visible ? _hScroll.Height : 0);
            int x = b + RowHeaderWidth, y = b + HeaderHeight;
            return new Rectangle(x, y, Math.Max(0, right - x), Math.Max(0, bottom - y));
        }
    }

    internal IEnumerable<DataGridViewColumn> DisplayedColumns => Columns.InDisplayOrder.Where(c => c.Visible);

    private int ColumnsTotalWidth => DisplayedColumns.Sum(c => c.Width);

    /// <summary>X of a column's left edge in client coordinates (after horizontal scrolling), or null when hidden.</summary>
    private int? ColumnLeft(DataGridViewColumn column)
    {
        int x = DataArea.X;
        foreach (DataGridViewColumn c in DisplayedColumns)
        {
            if (c == column) return c.Frozen ? x : x - _hOffset;
            x += c.Width;
        }
        return null;
    }

    private int FullyVisibleRowCount => Math.Max(0, DataArea.Height / UniformRowHeight);

    public int DisplayedRowCount(bool includePartialRow)
    {
        if (Rows.Count == 0) return 0;
        int h = DataArea.Height, rh = UniformRowHeight;
        int n = includePartialRow ? (h + rh - 1) / rh : h / rh;
        return Math.Max(0, Math.Min(n, Rows.Count - _firstRow));
    }

    public int DisplayedColumnCount(bool includePartialColumns)
    {
        Rectangle area = DataArea;
        int n = 0;
        foreach (DataGridViewColumn c in DisplayedColumns)
        {
            int left = ColumnLeft(c)!.Value;
            int right = left + c.Width;
            if (includePartialColumns ? right > area.Left && left < area.Right : left >= area.Left && right <= area.Right) n++;
        }
        return n;
    }

    internal bool IsRowDisplayed(int rowIndex) => rowIndex >= _firstRow && rowIndex < _firstRow + DisplayedRowCount(true);
    internal bool IsColumnDisplayed(DataGridViewColumn c) => c.Visible && ColumnLeft(c) is int l && l + c.Width > DataArea.Left && l < DataArea.Right;

    public Rectangle GetRowDisplayRectangle(int rowIndex, bool cutOverflow)
    {
        if (!IsRowDisplayed(rowIndex)) return Rectangle.Empty;
        Rectangle area = DataArea;
        Rectangle r = new(BorderWidth, area.Y + ((rowIndex - _firstRow) * UniformRowHeight), area.Right - BorderWidth, Rows[rowIndex].Height);
        return cutOverflow ? Rectangle.Intersect(r, new Rectangle(BorderWidth, area.Y, area.Right - BorderWidth, area.Height)) : r;
    }

    public Rectangle GetColumnDisplayRectangle(int columnIndex, bool cutOverflow)
    {
        DataGridViewColumn c = Columns[columnIndex];
        if (!IsColumnDisplayed(c)) return Rectangle.Empty;
        Rectangle area = DataArea;
        Rectangle r = new(ColumnLeft(c)!.Value, BorderWidth, c.Width, area.Bottom - BorderWidth);
        return cutOverflow ? Rectangle.Intersect(r, new Rectangle(area.X, BorderWidth, area.Width, area.Bottom - BorderWidth)) : r;
    }

    public Rectangle GetCellDisplayRectangle(int columnIndex, int rowIndex, bool cutOverflow)
    {
        if (columnIndex < 0 || rowIndex < 0) return Rectangle.Empty;
        Rectangle col = GetColumnDisplayRectangle(columnIndex, cutOverflow), row = GetRowDisplayRectangle(rowIndex, cutOverflow);
        if (col.IsEmpty || row.IsEmpty) return Rectangle.Empty;
        return new Rectangle(col.X, row.Y, col.Width, row.Height);
    }

    public HitTestInfo HitTest(int x, int y)
    {
        Rectangle area = DataArea;
        int col = -1, colX = -1;
        foreach (DataGridViewColumn c in DisplayedColumns)
        {
            int left = ColumnLeft(c)!.Value;
            if (x >= left && x < left + c.Width && x >= area.Left && x < area.Right) { col = c.Index; colX = left; break; }
        }
        if (ColumnHeadersVisible && y >= BorderWidth && y < area.Top)
        {
            return col >= 0 ? new HitTestInfo(col, -1, DataGridViewHitTestType.ColumnHeader, colX, BorderWidth)
                : new HitTestInfo(-1, -1, x < area.Left ? DataGridViewHitTestType.TopLeftHeader : DataGridViewHitTestType.None, -1, BorderWidth);
        }
        if (y < area.Top || y >= area.Bottom) return HitTestInfo.Nowhere;
        int row = _firstRow + ((y - area.Top) / UniformRowHeight);
        if (row < 0 || row >= Rows.Count) return HitTestInfo.Nowhere;
        int rowY = area.Top + ((row - _firstRow) * UniformRowHeight);
        if (RowHeadersVisible && x >= BorderWidth && x < area.Left) return new HitTestInfo(-1, row, DataGridViewHitTestType.RowHeader, BorderWidth, rowY);
        return col >= 0 ? new HitTestInfo(col, row, DataGridViewHitTestType.Cell, colX, rowY) : HitTestInfo.Nowhere;
    }

    // ---- scrolling ---------------------------------------------------------------------------------------

    private int MaxFirstRow => Math.Max(0, Rows.Count - Math.Max(1, FullyVisibleRowCount));

    public int FirstDisplayedScrollingRowIndex
    {
        get => Rows.Count == 0 ? -1 : _firstRow;
        set
        {
            if (Rows.Count == 0 && value <= 0) return;
            if (value < 0 || value >= Rows.Count) throw new ArgumentOutOfRangeException(nameof(value));
            SetFirstRow(value, ScrollEventType.ThumbPosition);
        }
    }

    private void SetFirstRow(int value, ScrollEventType type)
    {
        value = Math.Clamp(value, 0, MaxFirstRow);
        if (value == _firstRow) { SyncScrollBars(); return; }
        int old = _firstRow;
        _firstRow = value;
        SyncScrollBars();
        Invalidate();
        OnScroll(new ScrollEventArgs(type, old, value, ScrollOrientation.VerticalScroll));
    }

    public int FirstDisplayedScrollingColumnIndex
    {
        get => DisplayedColumns.FirstOrDefault(c => ColumnLeft(c) is int l && l + c.Width > DataArea.Left)?.Index ?? -1;
        set
        {
            int x = 0;
            foreach (DataGridViewColumn c in DisplayedColumns)
            {
                if (c.Index == value) { HorizontalScrollingOffset = x; return; }
                x += c.Width;
            }
        }
    }

    public int HorizontalScrollingOffset
    {
        get => _hOffset;
        set => SetHorizontalOffset(value, ScrollEventType.ThumbPosition);
    }

    private int MaxHorizontalOffset => Math.Max(0, ColumnsTotalWidth - DataArea.Width);

    private void SetHorizontalOffset(int value, ScrollEventType type)
    {
        value = Math.Clamp(value, 0, MaxHorizontalOffset);
        if (value == _hOffset) { SyncScrollBars(); return; }
        int old = _hOffset;
        _hOffset = value;
        SyncScrollBars();
        Invalidate();
        OnScroll(new ScrollEventArgs(type, old, value, ScrollOrientation.HorizontalScroll));
    }

    private void SyncScrollBars()
    {
        _vScroll.Maximum = Math.Max(0, Rows.Count - 1);
        _vScroll.LargeChange = Math.Max(1, FullyVisibleRowCount);
        _vScroll.SmallChange = 1;
        _vScroll.Value = _firstRow;
        _hScroll.Maximum = Math.Max(0, ColumnsTotalWidth - 1);
        _hScroll.LargeChange = Math.Max(1, DataArea.Width);
        _hScroll.SmallChange = 20;
        _hScroll.Value = _hOffset;
    }

    /// <summary>Applies Fill/auto column widths and positions the scroll bars (WinForms does this in its layout pass).</summary>
    internal void UpdateLayoutState()
    {
        if (_inLayout) return;
        if (PaintLayer.InRender) { Avalonia.Threading.Dispatcher.UIThread.Post(UpdateLayoutState, Avalonia.Threading.DispatcherPriority.Render); return; }
        _inLayout = true;
        try
        {
            int b = BorderWidth, sw = SystemInformation.VerticalScrollBarWidth, sh = SystemInformation.HorizontalScrollBarHeight;
            bool canV = ScrollBars is ScrollBars.Vertical or ScrollBars.Both, canH = ScrollBars is ScrollBars.Horizontal or ScrollBars.Both;
            int rowsHeight = Rows.Count * UniformRowHeight;
            int availH = Height - (2 * b) - HeaderHeight;
            bool needV = canV && rowsHeight > availH;
            ApplyAutoColumnWidths(Width - (2 * b) - RowHeaderWidth - (needV ? sw : 0));
            bool needH = canH && ColumnsTotalWidth > Width - (2 * b) - RowHeaderWidth - (needV ? sw : 0);
            if (needH && !needV && canV && rowsHeight > availH - sh)
            {
                needV = true;
                ApplyAutoColumnWidths(Width - (2 * b) - RowHeaderWidth - sw);
            }
            _vScroll.Visible = needV;
            _hScroll.Visible = needH;
            if (needV) _vScroll.Bounds = new Rectangle(Width - b - sw, b, sw, Math.Max(0, Height - (2 * b) - (needH ? sh : 0)));
            if (needH) _hScroll.Bounds = new Rectangle(b, Height - b - sh, Math.Max(0, Width - (2 * b) - (needV ? sw : 0)), sh);
            _firstRow = Math.Clamp(_firstRow, 0, MaxFirstRow);
            _hOffset = Math.Clamp(_hOffset, 0, MaxHorizontalOffset);
            SyncScrollBars();
        }
        finally
        {
            _inLayout = false;
        }
    }

    private void ApplyAutoColumnWidths(int available)
    {
        foreach (DataGridViewColumn c in DisplayedColumns)
        {
            DataGridViewAutoSizeColumnMode mode = c.InheritedAutoSizeMode;
            if (mode is DataGridViewAutoSizeColumnMode.AllCells or DataGridViewAutoSizeColumnMode.AllCellsExceptHeader or DataGridViewAutoSizeColumnMode.DisplayedCells or DataGridViewAutoSizeColumnMode.DisplayedCellsExceptHeader or DataGridViewAutoSizeColumnMode.ColumnHeader)
            {
                c.Width = MeasureColumn(c, mode);
            }
        }
        List<DataGridViewColumn> fill = DisplayedColumns.Where(c => c.InheritedAutoSizeMode == DataGridViewAutoSizeColumnMode.Fill).ToList();
        if (fill.Count == 0) return;
        int fixedWidth = DisplayedColumns.Where(c => !fill.Contains(c)).Sum(c => c.Width);
        int rest = Math.Max(0, available - fixedWidth);
        float total = Math.Max(1f, fill.Sum(c => c.FillWeight));
        int used = 0;
        for (int i = 0; i < fill.Count; i++)
        {
            int w = i == fill.Count - 1 ? rest - used : (int)(rest * fill[i].FillWeight / total);
            fill[i].Width = Math.Max(fill[i].MinimumWidth, w);
            used += fill[i].Width;
        }
    }

    private int MeasureColumn(DataGridViewColumn c, DataGridViewAutoSizeColumnMode mode)
    {
        int w = 0;
        Font font = Font;
        if (mode is DataGridViewAutoSizeColumnMode.AllCells or DataGridViewAutoSizeColumnMode.DisplayedCells or DataGridViewAutoSizeColumnMode.ColumnHeader && ColumnHeadersVisible)
        {
            w = TextRenderer.MeasureText(c.HeaderText, ColumnHeadersDefaultCellStyle.Font ?? font).Width + 12;
        }
        if (mode != DataGridViewAutoSizeColumnMode.ColumnHeader && !VirtualMode)
        {
            int from = mode is DataGridViewAutoSizeColumnMode.DisplayedCells or DataGridViewAutoSizeColumnMode.DisplayedCellsExceptHeader ? _firstRow : 0;
            int to = Math.Min(Rows.Count, from + 500);
            for (int r = from; r < to; r++)
            {
                object? v = GetFormattedValue(c.Index, r, out DataGridViewCellStyle st, out _);
                w = Math.Max(w, TextRenderer.MeasureText(v?.ToString(), st.Font ?? font).Width + 8);
            }
        }
        return Math.Max(c.MinimumWidth, w);
    }

    protected override void OnResize(EventArgs e)
    {
        UpdateLayoutState();
        base.OnResize(e);
    }

    protected override void OnLayout(LayoutEventArgs levent)
    {
        UpdateLayoutState();
        base.OnLayout(levent);
    }

    internal void Changed()
    {
        UpdateLayoutState();
        Invalidate();
    }

    internal void OnColumnWidthChangedInternal(DataGridViewColumn column)
    {
        OnColumnWidthChanged(new DataGridViewColumnEventArgs(column));
        if (!_inLayout) UpdateLayoutState();
        Invalidate();
    }

    internal void OnRowsAddedInternal(int index, int count) => OnRowsAdded(new DataGridViewRowsAddedEventArgs(index, count));

    internal void OnRowsRemovedInternal(int index, int count)
    {
        if (_currentCell is not null && (_currentCell.OwningRow is null || _currentCell.OwningRow.DataGridView is null))
        {
            _currentCell = null;
            OnCurrentCellChanged(EventArgs.Empty);
        }
        OnRowsRemoved(new DataGridViewRowsRemovedEventArgs(index, count));
    }

    // ---- selection ---------------------------------------------------------------------------------------

    internal int SelectedRowCount => _selectionOrder.Count;

    /// <summary>Selected rows, most recently selected first (as WinForms returns them).</summary>
    public DataGridViewSelectedRowCollection SelectedRows
    {
        get
        {
            DataGridViewSelectedRowCollection c = [];
            for (int i = _selectionOrder.Count - 1; i >= 0; i--) c.Add(_selectionOrder[i]);
            return c;
        }
    }

    internal void ForgetSelected(DataGridViewRow row)
    {
        row.SetSelectedSilently(false);
        if (_selectionOrder.Remove(row)) RaiseSelectionChanged();
    }

    internal void OnRowSelectedChanged(DataGridViewRow row)
    {
        if (row.Selected)
        {
            if (!MultiSelect) foreach (DataGridViewRow other in _selectionOrder.ToArray()) if (other != row) { other.SetSelectedSilently(false); _selectionOrder.Remove(other); }
            _selectionOrder.Add(row);
        }
        else
        {
            _selectionOrder.Remove(row);
        }
        Invalidate();
        RaiseSelectionChanged();
    }

    private void RaiseSelectionChanged()
    {
        if (_selectionBatch > 0) { _selectionDirty = true; return; }
        OnSelectionChanged(EventArgs.Empty);
    }

    private void BatchSelection(Action action)
    {
        _selectionBatch++;
        try { action(); }
        finally
        {
            if (--_selectionBatch == 0 && _selectionDirty)
            {
                _selectionDirty = false;
                OnSelectionChanged(EventArgs.Empty);
            }
        }
    }

    public void ClearSelection()
    {
        if (_selectionOrder.Count == 0) return;
        BatchSelection(() =>
        {
            foreach (DataGridViewRow r in _selectionOrder.ToArray()) r.Selected = false;
        });
    }

    protected void ClearSelection(int columnIndexException, int rowIndexException, bool selectExceptionElement)
    {
        BatchSelection(() =>
        {
            foreach (DataGridViewRow r in _selectionOrder.ToArray()) if (r.Index != rowIndexException) r.Selected = false;
            if (selectExceptionElement && rowIndexException >= 0 && rowIndexException < Rows.Count) Rows[rowIndexException].Selected = true;
        });
    }

    public void SelectAll()
    {
        if (!MultiSelect) return;
        BatchSelection(() => { foreach (DataGridViewRow r in Rows) r.Selected = true; });
    }

    public DataGridViewCell? CurrentCell
    {
        get => _currentCell;
        set
        {
            if (value is not null && (value.DataGridView != this || value.RowIndex < 0)) throw new ArgumentException("The cell does not belong to this DataGridView.");
            if (value == _currentCell) return;
            BatchSelection(() =>
            {
                _currentCell = value;
                if (value is not null)
                {
                    ClearSelection(-1, value.RowIndex, selectExceptionElement: true);
                    _anchorRow = value.RowIndex;
                    EnsureVisible(value.RowIndex);
                }
                OnCurrentCellChanged(EventArgs.Empty);
            });
            Invalidate();
        }
    }
    public DataGridViewRow? CurrentRow => _currentCell?.OwningRow;
    public Point CurrentCellAddress => _currentCell is null ? new Point(-1, -1) : new Point(_currentCell.ColumnIndex, _currentCell.RowIndex);

    private void EnsureVisible(int row)
    {
        int full = Math.Max(1, FullyVisibleRowCount);
        if (row < _firstRow) SetFirstRow(row, ScrollEventType.SmallDecrement);
        else if (row >= _firstRow + full) SetFirstRow(row - full + 1, ScrollEventType.SmallIncrement);
    }

    private int CurrentColumnIndexForNavigation => _currentCell?.ColumnIndex ?? DisplayedColumns.FirstOrDefault()?.Index ?? 0;

    /// <summary>Moves the current row as the keyboard or a click does: optionally extending (Shift) or toggling (Ctrl).</summary>
    private void NavigateTo(int row, bool extend, bool toggle)
    {
        if (Rows.Count == 0 || Columns.Count == 0) return;
        row = Math.Clamp(row, 0, Rows.Count - 1);
        int col = Math.Clamp(CurrentColumnIndexForNavigation, 0, Rows[row].Cells.Count - 1);
        BatchSelection(() =>
        {
            if (extend && MultiSelect && _anchorRow >= 0)
            {
                int anchor = _anchorRow;
                int lo = Math.Min(anchor, row), hi = Math.Max(anchor, row);
                foreach (DataGridViewRow r in _selectionOrder.ToArray()) if (r.Index < lo || r.Index > hi) r.Selected = false;
                Rows[anchor].Selected = true;
                for (int i = lo; i <= hi; i++) Rows[i].Selected = true;
                SetCurrentCellCore(Rows[row].Cells[col]);
                _anchorRow = anchor;
            }
            else if (toggle && MultiSelect)
            {
                Rows[row].Selected = !Rows[row].Selected;
                SetCurrentCellCore(Rows[row].Cells[col]);
                _anchorRow = row;
            }
            else
            {
                ClearSelection(-1, row, selectExceptionElement: true);
                SetCurrentCellCore(Rows[row].Cells[col]);
                _anchorRow = row;
            }
        });
        EnsureVisible(row);
    }

    private void SetCurrentCellCore(DataGridViewCell cell)
    {
        if (cell == _currentCell) return;
        _currentCell = cell;
        OnCurrentCellChanged(EventArgs.Empty);
    }

    // ---- values and styles ------------------------------------------------------------------------------

    internal DataGridViewCell? GetCellForPaint(int col, int row) => row >= 0 && row < Rows.Count && col >= 0 && col < Rows[row].Cells.Count ? Rows[row].Cells[col] : null;

    internal DataGridViewCellStyle GetInheritedColumnStyle(DataGridViewColumn c)
    {
        DataGridViewCellStyle st = new(DefaultCellStyle);
        st.ApplyStyle(c.DefaultCellStyle);
        return st;
    }

    internal DataGridViewCellStyle GetInheritedRowStyle(int row)
    {
        DataGridViewCellStyle st = new(DefaultCellStyle);
        st.ApplyStyle(RowsDefaultCellStyle);
        if ((row & 1) == 1) st.ApplyStyle(AlternatingRowsDefaultCellStyle);
        if (row >= 0 && row < Rows.Count) st.ApplyStyle(Rows[row].DefaultCellStyle);
        return st;
    }

    internal DataGridViewCellStyle GetInheritedCellStyle(int col, int row)
    {
        DataGridViewCellStyle st = new(DefaultCellStyle);
        if (col >= 0 && col < Columns.Count) st.ApplyStyle(Columns[col].DefaultCellStyle);
        st.ApplyStyle(RowsDefaultCellStyle);
        if ((row & 1) == 1) st.ApplyStyle(AlternatingRowsDefaultCellStyle);
        if (row >= 0 && row < Rows.Count)
        {
            st.ApplyStyle(Rows[row].DefaultCellStyle);
            if (col >= 0 && col < Rows[row].Cells.Count) st.ApplyStyle(Rows[row].Cells[col].Style);
        }
        if (st.Font is null) st.Font = Font;
        if (st.ForeColor.IsEmpty) st.ForeColor = ForeColor;
        if (st.BackColor.IsEmpty) st.BackColor = SystemColors.Window;
        if (st.SelectionBackColor.IsEmpty) st.SelectionBackColor = SystemColors.Highlight;
        if (st.SelectionForeColor.IsEmpty) st.SelectionForeColor = SystemColors.HighlightText;
        return st;
    }

    private object? GetValue(int col, int row)
    {
        DataGridViewCell? cell = GetCellForPaint(col, row);
        if (VirtualMode && CellValueNeeded is not null)
        {
            DataGridViewCellValueEventArgs e = new(col, row);
            OnCellValueNeeded(e);
            return e.Value;
        }
        return cell?.Value;
    }

    internal object? GetFormattedValue(int col, int row, out DataGridViewCellStyle style, out object? value)
    {
        style = GetInheritedCellStyle(col, row);
        value = GetValue(col, row);
        DataGridViewCellFormattingEventArgs e = new(col, row, value, typeof(string), style);
        OnCellFormatting(e);
        style = e.CellStyle ?? style;
        if (e.FormattingApplied) return e.Value;
        object? v = e.Value;
        if (v is null || v is DBNull) return style.NullValue ?? (GetCellForPaint(col, row) is DataGridViewCheckBoxCell or DataGridViewImageCell ? null : "");
        if (GetCellForPaint(col, row) is DataGridViewCheckBoxCell or DataGridViewImageCell) return v;
        if (v is IFormattable f && !string.IsNullOrEmpty(style.Format)) return f.ToString(style.Format, style.FormatProvider);
        return v.ToString();
    }

    // ---- painting ----------------------------------------------------------------------------------------

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        Rectangle area = DataArea;
        g.FillRectangle(new SolidBrush(BackgroundColor), ClientRectangle);
        DataGridViewColumn[] columns = DisplayedColumns.ToArray();
        int rowH = UniformRowHeight;
        int last = Math.Min(Rows.Count, _firstRow + ((area.Height + rowH - 1) / rowH));
        Pen? gridPen = CellBorderStyle == DataGridViewCellBorderStyle.None ? null : new Pen(GridColor);

        for (int ri = _firstRow; ri < last; ri++)
        {
            DataGridViewRow r = Rows[ri];
            if (!r.Visible) continue;
            int y = area.Y + ((ri - _firstRow) * rowH);
            DataGridViewElementStates rowState = DataGridViewElementStates.Visible | DataGridViewElementStates.Displayed | (r.Selected ? DataGridViewElementStates.Selected : 0);
            Rectangle rowBounds = new(area.X - _hOffset, y, Math.Max(area.Width, ColumnsTotalWidth), r.Height);
            DataGridViewCellStyle rowStyle = GetInheritedRowStyle(ri);
            g.SetClip(Rectangle.Intersect(new Rectangle(BorderWidth, y, area.Right - BorderWidth, r.Height), new Rectangle(BorderWidth, area.Y, area.Right - BorderWidth, area.Height)));
            DataGridViewRowPrePaintEventArgs pre = new(this, g, e.ClipRectangle, rowBounds, ri, rowState, null, rowStyle, ri == _firstRow, ri == Rows.Count - 1) { PaintParts = DataGridViewPaintParts.All };
            OnRowPrePaint(pre);
            g.ResetClip();
            if (!pre.Handled)
            {
                int x = area.X;
                foreach (DataGridViewColumn c in columns)
                {
                    int left = c.Frozen ? x : x - _hOffset;
                    x += c.Width;
                    if (left + c.Width <= area.Left || left >= area.Right) continue;
                    Rectangle cell = new(left, y, c.Width, r.Height);
                    object? formatted = GetFormattedValue(c.Index, ri, out DataGridViewCellStyle style, out object? value);
                    DataGridViewElementStates cellState = rowState | (c.ReadOnly || ReadOnly ? DataGridViewElementStates.ReadOnly : 0) | (c.Frozen ? DataGridViewElementStates.Frozen : 0);
                    g.SetClip(Rectangle.Intersect(cell, area));
                    DataGridViewCellPaintingEventArgs pe = new(this, g, e.ClipRectangle, cell, ri, c.Index, cellState, value, formatted, null, style, null, pre.PaintParts) { Owner = this };
                    OnCellPainting(pe);
                    if (!pe.Handled)
                    {
                        pe.Paint(cell, DataGridViewPaintParts.All);
                        if (gridPen is not null)
                        {
                            g.DrawLine(gridPen, cell.Left, cell.Bottom - 1, cell.Right - 1, cell.Bottom - 1);
                            g.DrawLine(gridPen, cell.Right - 1, cell.Top, cell.Right - 1, cell.Bottom - 1);
                        }
                    }
                    g.ResetClip();
                }
                if (RowHeadersVisible)
                {
                    Rectangle rh = new(BorderWidth, y, RowHeadersWidth, r.Height);
                    g.FillRectangle(new SolidBrush(SystemColors.Control), rh);
                    if (_currentCell?.RowIndex == ri) DrawCurrentRowGlyph(g, rh);
                    g.DrawLine(new Pen(SystemColors.ControlDark), rh.Right - 1, rh.Top, rh.Right - 1, rh.Bottom - 1);
                    g.DrawLine(new Pen(SystemColors.ControlDark), rh.Left, rh.Bottom - 1, rh.Right - 1, rh.Bottom - 1);
                }
            }
            g.SetClip(Rectangle.Intersect(new Rectangle(BorderWidth, y, area.Right - BorderWidth, r.Height), new Rectangle(BorderWidth, area.Y, area.Right - BorderWidth, area.Height)));
            OnRowPostPaint(new DataGridViewRowPostPaintEventArgs(this, g, e.ClipRectangle, rowBounds, ri, rowState, null, rowStyle, ri == _firstRow, ri == Rows.Count - 1));
            g.ResetClip();
        }

        if (ColumnHeadersVisible) PaintColumnHeaders(g, columns, area);
        if (_vScroll.Visible && _hScroll.Visible)
        {
            g.FillRectangle(new SolidBrush(SystemColors.Control), new Rectangle(_vScroll.Left, _hScroll.Top, _vScroll.Width, _hScroll.Height));
        }
        if (BorderStyle != BorderStyle.None)
        {
            g.DrawRectangle(new Pen(SystemColors.ControlDark), new Rectangle(0, 0, Width - 1, Height - 1));
        }
        base.OnPaint(e);
    }

    private static void DrawCurrentRowGlyph(Graphics g, Rectangle rh)
    {
        int cx = rh.Left + (rh.Width / 2), cy = rh.Top + (rh.Height / 2);
        g.FillPolygon(new SolidBrush(SystemColors.ControlText), [new Point(cx - 2, cy - 4), new Point(cx + 2, cy), new Point(cx - 2, cy + 4)]);
    }

    private void PaintColumnHeaders(Graphics g, DataGridViewColumn[] columns, Rectangle area)
    {
        int b = BorderWidth;
        Rectangle headerArea = new(b, b, area.Right - b, ColumnHeadersHeight);
        DataGridViewCellStyle hs = new(ColumnHeadersDefaultCellStyle);
        Color back = hs.BackColor.IsEmpty ? SystemColors.Control : hs.BackColor;
        Color fore = hs.ForeColor.IsEmpty ? SystemColors.ControlText : hs.ForeColor;
        Font font = hs.Font ?? Font;
        g.FillRectangle(new SolidBrush(back), headerArea);
        Pen line = new(SystemColors.ControlDark);
        g.SetClip(new Rectangle(area.X, b, area.Width, ColumnHeadersHeight));
        int x = area.X;
        foreach (DataGridViewColumn c in columns)
        {
            int left = c.Frozen ? x : x - _hOffset;
            x += c.Width;
            Rectangle hr = new(left, b, c.Width, ColumnHeadersHeight);
            TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
            flags |= (hs.Alignment) switch
            {
                DataGridViewContentAlignment.TopCenter or DataGridViewContentAlignment.MiddleCenter or DataGridViewContentAlignment.BottomCenter => TextFormatFlags.HorizontalCenter,
                DataGridViewContentAlignment.TopRight or DataGridViewContentAlignment.MiddleRight or DataGridViewContentAlignment.BottomRight => TextFormatFlags.Right,
                _ => 0,
            };
            TextRenderer.DrawText(g, c.HeaderText, font, new Rectangle(hr.X + 4, hr.Y, Math.Max(0, hr.Width - 8 - (c.HeaderCell.SortGlyphDirection != SortOrder.None ? 10 : 0)), hr.Height), fore, flags);
            if (c.HeaderCell.SortGlyphDirection != SortOrder.None)
            {
                int gx = hr.Right - 12, gy = hr.Top + (hr.Height / 2);
                Point[] tri = c.HeaderCell.SortGlyphDirection == SortOrder.Ascending
                    ? [new Point(gx, gy + 2), new Point(gx + 7, gy + 2), new Point(gx + 3, gy - 2)]
                    : [new Point(gx, gy - 2), new Point(gx + 7, gy - 2), new Point(gx + 3, gy + 2)];
                g.FillPolygon(new SolidBrush(SystemColors.ControlDark), tri);
            }
            g.DrawLine(line, hr.Right - 1, hr.Top + 3, hr.Right - 1, hr.Bottom - 4);
        }
        g.ResetClip();
        g.DrawLine(line, b, b + ColumnHeadersHeight - 1, area.Right - 1, b + ColumnHeadersHeight - 1);
        if (RowHeadersVisible) g.DrawLine(line, b + RowHeadersWidth - 1, b, b + RowHeadersWidth - 1, b + ColumnHeadersHeight - 1);
    }

    internal static void PaintCellContent(Graphics g, Rectangle bounds, DataGridViewCell? cell, object? formattedValue, DataGridViewCellStyle style, bool selected)
    {
        Color fore = selected ? (style.SelectionForeColor.IsEmpty ? SystemColors.HighlightText : style.SelectionForeColor) : (style.ForeColor.IsEmpty ? SystemColors.WindowText : style.ForeColor);
        switch (cell)
        {
            case DataGridViewCheckBoxCell:
            {
                bool check = formattedValue switch { bool bv => bv, CheckState cs => cs == CheckState.Checked, string sv => bool.TryParse(sv, out bool pb) && pb, _ => false };
                Rectangle box = new(bounds.X + ((bounds.Width - 13) / 2), bounds.Y + ((bounds.Height - 13) / 2), 13, 13);
                ControlPaint.DrawCheckBox(g, box, check ? ButtonState.Checked : ButtonState.Normal);
                return;
            }
            case DataGridViewImageCell:
                if (formattedValue is Image img)
                {
                    g.DrawImage(img, bounds.X + ((bounds.Width - img.Width) / 2), bounds.Y + ((bounds.Height - img.Height) / 2));
                }
                return;
            case DataGridViewButtonCell:
                ControlPaint.DrawButton(g, Rectangle.Inflate(bounds, -1, -1), ButtonState.Normal);
                TextRenderer.DrawText(g, formattedValue?.ToString(), style.Font, bounds, SystemColors.ControlText, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                return;
        }
        string? text = formattedValue?.ToString();
        if (string.IsNullOrEmpty(text)) return;
        TextFormatFlags flags = TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
        flags |= style.WrapMode == DataGridViewTriState.True ? TextFormatFlags.WordBreak : TextFormatFlags.SingleLine;
        flags |= style.Alignment switch
        {
            DataGridViewContentAlignment.TopLeft or DataGridViewContentAlignment.TopCenter or DataGridViewContentAlignment.TopRight => TextFormatFlags.Top,
            DataGridViewContentAlignment.BottomLeft or DataGridViewContentAlignment.BottomCenter or DataGridViewContentAlignment.BottomRight => TextFormatFlags.Bottom,
            _ => TextFormatFlags.VerticalCenter,
        };
        flags |= style.Alignment switch
        {
            DataGridViewContentAlignment.TopCenter or DataGridViewContentAlignment.MiddleCenter or DataGridViewContentAlignment.BottomCenter => TextFormatFlags.HorizontalCenter,
            DataGridViewContentAlignment.TopRight or DataGridViewContentAlignment.MiddleRight or DataGridViewContentAlignment.BottomRight => TextFormatFlags.Right,
            _ => 0,
        };
        Padding p = style.Padding;
        Rectangle tr = new(bounds.X + 2 + p.Left, bounds.Y + p.Top, Math.Max(0, bounds.Width - 4 - p.Horizontal), Math.Max(0, bounds.Height - p.Vertical - 1));
        TextRenderer.DrawText(g, text, style.Font, tr, fore, flags);
    }

    // ---- input -------------------------------------------------------------------------------------------

    private DataGridViewColumn? ColumnResizeTarget(int x, int y)
    {
        if (!AllowUserToResizeColumns || !ColumnHeadersVisible || y < BorderWidth || y >= DataArea.Top) return null;
        foreach (DataGridViewColumn c in DisplayedColumns)
        {
            if (ColumnLeft(c) is int l && Math.Abs(l + c.Width - x) <= 3 && c.Resizable != DataGridViewTriState.False && c.InheritedAutoSizeMode is DataGridViewAutoSizeColumnMode.None or DataGridViewAutoSizeColumnMode.NotSet) return c;
        }
        return null;
    }

    private DataGridViewCellMouseEventArgs CellArgs(HitTestInfo hit, MouseEventArgs e) => new(hit.ColumnIndex, hit.RowIndex, e.X - hit.ColumnX, e.Y - hit.RowY, e);

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (!Focused) Focus();
        if (e.Button == MouseButtons.Left && ColumnResizeTarget(e.X, e.Y) is { } resize)
        {
            _resizingColumn = resize;
            _resizeStartX = e.X;
            _resizeStartWidth = resize.Width;
            return;
        }
        HitTestInfo hit = HitTest(e.X, e.Y);
        _mouseDownCell = (hit.ColumnIndex, hit.RowIndex);
        if (hit.Type is DataGridViewHitTestType.Cell or DataGridViewHitTestType.RowHeader)
        {
            if (hit.Type == DataGridViewHitTestType.Cell) OnCellMouseDown(CellArgs(hit, e));
            bool ctrl = (ModifierKeys & Keys.Control) != 0, shift = (ModifierKeys & Keys.Shift) != 0;
            if (e.Button == MouseButtons.Left || (e.Button == MouseButtons.Right && !Rows[hit.RowIndex].Selected))
            {
                int col = hit.ColumnIndex >= 0 ? hit.ColumnIndex : CurrentColumnIndexForNavigation;
                if (hit.ColumnIndex >= 0 && _currentCell?.ColumnIndex != col && _currentCell is not null && !shift && !ctrl && e.Button == MouseButtons.Left)
                {
                    _currentCell = Rows[_currentCell.RowIndex].Cells[col];
                }
                NavigateTo(hit.RowIndex, shift && e.Button == MouseButtons.Left, ctrl && e.Button == MouseButtons.Left);
                if (hit.ColumnIndex >= 0 && _currentCell is not null && _currentCell.ColumnIndex != col && hit.RowIndex < Rows.Count)
                {
                    SetCurrentCellCore(Rows[hit.RowIndex].Cells[col]);
                }
            }
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_resizingColumn is not null)
        {
            _resizingColumn = null;
            return;
        }
        HitTestInfo hit = HitTest(e.X, e.Y);
        if (hit.Type == DataGridViewHitTestType.Cell)
        {
            DataGridViewCellMouseEventArgs args = CellArgs(hit, e);
            OnCellMouseUp(args);
            if (_mouseDownCell == (hit.ColumnIndex, hit.RowIndex))
            {
                OnCellMouseClick(args);
                OnCellClick(new DataGridViewCellEventArgs(hit.ColumnIndex, hit.RowIndex));
                OnCellContentClick(new DataGridViewCellEventArgs(hit.ColumnIndex, hit.RowIndex));
            }
        }
        else if (hit.Type == DataGridViewHitTestType.ColumnHeader && _mouseDownCell == (hit.ColumnIndex, -1))
        {
            DataGridViewCellMouseEventArgs args = CellArgs(hit, e);
            OnColumnHeaderMouseClick(args);
            DataGridViewColumn c = Columns[hit.ColumnIndex];
            if (c.SortMode == DataGridViewColumnSortMode.Automatic && e.Button == MouseButtons.Left)
            {
                ListSortDirection dir = SortedColumn == c && SortOrder == SortOrder.Ascending ? ListSortDirection.Descending : ListSortDirection.Ascending;
                Sort(c, dir);
            }
        }
        _mouseDownCell = (-1, -1);
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        HitTestInfo hit = HitTest(e.X, e.Y);
        if (hit.Type == DataGridViewHitTestType.Cell)
        {
            OnCellMouseDoubleClick(CellArgs(hit, e));
            OnCellDoubleClick(new DataGridViewCellEventArgs(hit.ColumnIndex, hit.RowIndex));
            OnCellContentDoubleClick(new DataGridViewCellEventArgs(hit.ColumnIndex, hit.RowIndex));
        }
        else if (hit.Type == DataGridViewHitTestType.ColumnHeader)
        {
            ColumnHeaderMouseDoubleClick?.Invoke(this, CellArgs(hit, e));
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_resizingColumn is not null)
        {
            _resizingColumn.Width = Math.Max(_resizingColumn.MinimumWidth, _resizeStartWidth + e.X - _resizeStartX);
            return;
        }
        Cursor = ColumnResizeTarget(e.X, e.Y) is not null ? Cursors.VSplit : Cursors.Default;
        HitTestInfo hit = HitTest(e.X, e.Y);
        (int, int) cell = hit.Type == DataGridViewHitTestType.Cell ? (hit.ColumnIndex, hit.RowIndex) : (-1, -1);
        if (cell != _hover)
        {
            if (_hover.Row >= 0) OnCellMouseLeave(new DataGridViewCellEventArgs(_hover.Col, _hover.Row));
            _hover = cell;
            if (_hover.Row >= 0) OnCellMouseEnter(new DataGridViewCellEventArgs(_hover.Col, _hover.Row));
        }
        if (hit.Type == DataGridViewHitTestType.Cell) OnCellMouseMove(CellArgs(hit, e));
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hover.Row >= 0)
        {
            OnCellMouseLeave(new DataGridViewCellEventArgs(_hover.Col, _hover.Row));
            _hover = (-1, -1);
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if ((ModifierKeys & Keys.Shift) != 0)
        {
            SetHorizontalOffset(_hOffset - (e.Delta / 120 * 40), e.Delta > 0 ? ScrollEventType.SmallDecrement : ScrollEventType.SmallIncrement);
            return;
        }
        int rows = -e.Delta * SystemInformation.MouseWheelScrollLines / SystemInformation.MouseWheelScrollDelta;
        if (rows != 0) SetFirstRow(_firstRow + rows, rows < 0 ? ScrollEventType.SmallDecrement : ScrollEventType.SmallIncrement);
    }

    protected override bool IsInputKey(Keys keyData) => (keyData & Keys.KeyCode) is Keys.Up or Keys.Down or Keys.PageUp or Keys.PageDown or Keys.Home or Keys.End or Keys.Left or Keys.Right || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || Rows.Count == 0) return;
        int cur = _currentCell?.RowIndex ?? -1;
        int page = Math.Max(1, FullyVisibleRowCount - 1);
        int target = e.KeyCode switch
        {
            Keys.Up => cur - 1,
            Keys.Down => cur + 1,
            Keys.PageUp => cur - page,
            Keys.PageDown => cur + page,
            Keys.Home when e.Control || SelectionMode == DataGridViewSelectionMode.FullRowSelect => 0,
            Keys.End when e.Control || SelectionMode == DataGridViewSelectionMode.FullRowSelect => Rows.Count - 1,
            _ => int.MinValue,
        };
        if (target != int.MinValue)
        {
            if (cur < 0) target = Math.Max(0, target);
            NavigateTo(target, e.Shift, false);
            e.Handled = true;
            return;
        }
        if (e.KeyCode == Keys.A && e.Control) { SelectAll(); e.Handled = true; }
        else if (e.KeyCode == Keys.Space && cur >= 0 && e.Control) { Rows[cur].Selected = !Rows[cur].Selected; e.Handled = true; }
    }

    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

    // ---- misc API ----------------------------------------------------------------------------------------

    public void Sort(DataGridViewColumn dataGridViewColumn, ListSortDirection direction)
    {
        if (SortedColumn is not null) SortedColumn.HeaderCell.SortGlyphDirection = SortOrder.None;
        SortedColumn = dataGridViewColumn;
        SortOrder = direction == ListSortDirection.Ascending ? SortOrder.Ascending : SortOrder.Descending;
        dataGridViewColumn.HeaderCell.SortGlyphDirection = SortOrder;
        if (!VirtualMode && DataSource is null)
        {
            int col = dataGridViewColumn.Index;
            List<DataGridViewRow> rows = [.. Rows];
            Comparison<DataGridViewRow> cmp = (a, b) => Comparer<object?>.Default.Compare(a.Cells[col].Value, b.Cells[col].Value);
            rows.Sort(direction == ListSortDirection.Ascending ? cmp : (a, b) => cmp(b, a));
            ReorderRows(rows);
        }
        OnSorted(EventArgs.Empty);
    }

    public void Sort(IComparer comparer)
    {
        List<DataGridViewRow> rows = [.. Rows];
        rows.Sort((a, b) => comparer.Compare(a, b));
        ReorderRows(rows);
        OnSorted(EventArgs.Empty);
    }

    private void ReorderRows(List<DataGridViewRow> rows)
    {
        for (int i = 0; i < rows.Count; i++)
        {
            ((List<DataGridViewRow>)Rows)[i] = rows[i];
            rows[i].Index = i;
        }
        Invalidate();
    }

    public void AutoResizeColumns() => AutoResizeColumns(DataGridViewAutoSizeColumnsMode.AllCells);
    public void AutoResizeColumns(DataGridViewAutoSizeColumnsMode autoSizeColumnsMode)
    {
        foreach (DataGridViewColumn c in DisplayedColumns) c.Width = MeasureColumn(c, (DataGridViewAutoSizeColumnMode)(int)autoSizeColumnsMode);
    }
    public void AutoResizeColumn(int columnIndex) => AutoResizeColumn(columnIndex, DataGridViewAutoSizeColumnMode.AllCells);
    public void AutoResizeColumn(int columnIndex, DataGridViewAutoSizeColumnMode autoSizeColumnMode) => Columns[columnIndex].Width = MeasureColumn(Columns[columnIndex], autoSizeColumnMode);
    public void AutoResizeRows() { }
    public void AutoResizeRows(DataGridViewAutoSizeRowsMode autoSizeRowsMode) { }
    public void AutoResizeColumnHeadersHeight() { ColumnHeadersHeight = Math.Max(ColumnHeadersHeight, TextRenderer.MeasureText("Ag", ColumnHeadersDefaultCellStyle.Font ?? Font).Height + 8); }
    public void InvalidateRow(int rowIndex) => Invalidate();
    public void UpdateCellValue(int columnIndex, int rowIndex) => Invalidate();
    public void InvalidateCell(int columnIndex, int rowIndex) => Invalidate();
    public void InvalidateCell(DataGridViewCell cell) => Invalidate();
    public void InvalidateColumn(int columnIndex) => Invalidate();
    public void UpdateRowHeightInfo(int rowIndex, bool updateToEnd) { }
    public bool BeginEdit(bool selectAll) => false;
    public bool EndEdit() => true;
    public bool EndEdit(DataGridViewDataErrorContexts context) => true;
    public bool CancelEdit() => true;
    public bool CommitEdit(DataGridViewDataErrorContexts context) => true;
    public void NotifyCurrentCellDirty(bool dirty) { }
    public void BeginInit() { }
    public void EndInit() => Changed();

    public sealed class HitTestInfo
    {
        public static readonly HitTestInfo Nowhere = new(-1, -1, DataGridViewHitTestType.None, -1, -1);
        internal HitTestInfo(int column, int row, DataGridViewHitTestType type, int columnX, int rowY) { ColumnIndex = column; RowIndex = row; Type = type; ColumnX = columnX; RowY = rowY; }
        public int ColumnIndex { get; }
        public int RowIndex { get; }
        public DataGridViewHitTestType Type { get; }
        public int ColumnX { get; }
        public int RowY { get; }
    }

    protected virtual void OnCellPainting(DataGridViewCellPaintingEventArgs e) => CellPainting?.Invoke(this, e);
    protected virtual void OnCellFormatting(DataGridViewCellFormattingEventArgs e) => CellFormatting?.Invoke(this, e);
    protected virtual void OnCellValueNeeded(DataGridViewCellValueEventArgs e) => CellValueNeeded?.Invoke(this, e);
    protected virtual void OnCellMouseDown(DataGridViewCellMouseEventArgs e) => CellMouseDown?.Invoke(this, e);
    protected virtual void OnCellMouseUp(DataGridViewCellMouseEventArgs e) => CellMouseUp?.Invoke(this, e);
    protected virtual void OnCellMouseClick(DataGridViewCellMouseEventArgs e) => CellMouseClick?.Invoke(this, e);
    protected virtual void OnCellMouseDoubleClick(DataGridViewCellMouseEventArgs e) => CellMouseDoubleClick?.Invoke(this, e);
    protected virtual void OnCellMouseMove(DataGridViewCellMouseEventArgs e) => CellMouseMove?.Invoke(this, e);
    protected virtual void OnCellMouseEnter(DataGridViewCellEventArgs e) => CellMouseEnter?.Invoke(this, e);
    protected virtual void OnCellMouseLeave(DataGridViewCellEventArgs e) => CellMouseLeave?.Invoke(this, e);
    protected virtual void OnCellClick(DataGridViewCellEventArgs e) => CellClick?.Invoke(this, e);
    protected virtual void OnCellDoubleClick(DataGridViewCellEventArgs e) => CellDoubleClick?.Invoke(this, e);
    protected virtual void OnCellContentClick(DataGridViewCellEventArgs e) => CellContentClick?.Invoke(this, e);
    protected virtual void OnCellContentDoubleClick(DataGridViewCellEventArgs e) => CellContentDoubleClick?.Invoke(this, e);
    protected virtual void OnColumnHeaderMouseClick(DataGridViewCellMouseEventArgs e) => ColumnHeaderMouseClick?.Invoke(this, e);
    protected virtual void OnSelectionChanged(EventArgs e) => SelectionChanged?.Invoke(this, e);
    protected virtual void OnCurrentCellChanged(EventArgs e) => CurrentCellChanged?.Invoke(this, e);
    protected virtual void OnColumnWidthChanged(DataGridViewColumnEventArgs e) => ColumnWidthChanged?.Invoke(this, e);
    protected virtual void OnRowPrePaint(DataGridViewRowPrePaintEventArgs e) => RowPrePaint?.Invoke(this, e);
    protected virtual void OnRowPostPaint(DataGridViewRowPostPaintEventArgs e) => RowPostPaint?.Invoke(this, e);
    protected virtual void OnRowsAdded(DataGridViewRowsAddedEventArgs e) => RowsAdded?.Invoke(this, e);
    protected virtual void OnRowsRemoved(DataGridViewRowsRemovedEventArgs e) => RowsRemoved?.Invoke(this, e);
    protected virtual void OnScroll(ScrollEventArgs e) => Scroll?.Invoke(this, e);
    protected virtual void OnSorted(EventArgs e) => Sorted?.Invoke(this, e);
    protected virtual void OnDataSourceChanged(EventArgs e) => DataSourceChanged?.Invoke(this, e);
    public event DataGridViewCellPaintingEventHandler? CellPainting;
    public event DataGridViewCellFormattingEventHandler? CellFormatting;
    public event DataGridViewCellMouseEventHandler? CellMouseDown;
    public event DataGridViewCellMouseEventHandler? CellMouseUp;
    public event DataGridViewCellMouseEventHandler? CellMouseClick;
    public event DataGridViewCellMouseEventHandler? CellMouseDoubleClick;
    public event DataGridViewCellMouseEventHandler? CellMouseMove;
    public event DataGridViewCellMouseEventHandler? ColumnHeaderMouseClick;
    public event DataGridViewCellMouseEventHandler? ColumnHeaderMouseDoubleClick;
    public event DataGridViewCellEventHandler? CellMouseEnter;
    public event DataGridViewCellEventHandler? CellMouseLeave;
    public event DataGridViewCellEventHandler? CellClick;
    public event DataGridViewCellEventHandler? CellDoubleClick;
    public event DataGridViewCellEventHandler? CellContentClick;
    public event DataGridViewCellEventHandler? CellContentDoubleClick;
    public event DataGridViewCellEventHandler? CellValueChanged;
    public event DataGridViewCellEventHandler? CellEndEdit;
    public event DataGridViewCellEventHandler? CellEnter;
    public event DataGridViewCellEventHandler? CellLeave;
    public event DataGridViewCellEventHandler? RowEnter;
    public event DataGridViewCellEventHandler? CurrentCellChanged2;
    public event DataGridViewCellCancelEventHandler? CellBeginEdit;
    public event DataGridViewCellValueEventHandler? CellValueNeeded;
    public event DataGridViewCellValueEventHandler? CellValuePushed;
    public event DataGridViewDataErrorEventHandler? DataError;
    public event DataGridViewBindingCompleteEventHandler? DataBindingComplete;
    public event DataGridViewColumnEventHandler? ColumnWidthChanged;
    public event DataGridViewColumnEventHandler? ColumnDisplayIndexChanged;
    public event DataGridViewRowEventHandler? DefaultValuesNeeded;
    public event DataGridViewRowsAddedEventHandler? RowsAdded;
    public event DataGridViewRowsRemovedEventHandler? RowsRemoved;
    public event DataGridViewRowPrePaintEventHandler? RowPrePaint;
    public event DataGridViewRowPostPaintEventHandler? RowPostPaint;
    public event DataGridViewEditingControlShowingEventHandler? EditingControlShowing;
    public event EventHandler? SelectionChanged;
    public event EventHandler? CurrentCellChanged;
    public event EventHandler? CurrentCellDirtyStateChanged;
    public event EventHandler? Sorted;
    public event EventHandler? DataSourceChanged;
    public event ScrollEventHandler? Scroll;
}

public class DataGridViewRowsRemovedEventArgs : EventArgs { public DataGridViewRowsRemovedEventArgs(int rowIndex, int rowCount) { RowIndex = rowIndex; RowCount = rowCount; } public int RowIndex { get; } public int RowCount { get; } }
public delegate void DataGridViewRowsRemovedEventHandler(object? sender, DataGridViewRowsRemovedEventArgs e);
public class DataGridViewRowPrePaintEventArgs : HandledEventArgs
{
    public DataGridViewRowPrePaintEventArgs(DataGridView dataGridView, Graphics graphics, Rectangle clipBounds, Rectangle rowBounds, int rowIndex, DataGridViewElementStates rowState, string? errorText, DataGridViewCellStyle inheritedRowStyle, bool isFirstDisplayedRow, bool isLastVisibleRow) { Graphics = graphics; ClipBounds = clipBounds; RowBounds = rowBounds; RowIndex = rowIndex; State = rowState; InheritedRowStyle = inheritedRowStyle; }
    public Graphics Graphics { get; }
    public Rectangle ClipBounds { get; set; }
    public Rectangle RowBounds { get; }
    public int RowIndex { get; }
    public DataGridViewElementStates State { get; }
    public DataGridViewCellStyle InheritedRowStyle { get; }
    public DataGridViewPaintParts PaintParts { get; set; }
}
public delegate void DataGridViewRowPrePaintEventHandler(object? sender, DataGridViewRowPrePaintEventArgs e);
public class DataGridViewRowPostPaintEventArgs : EventArgs
{
    public DataGridViewRowPostPaintEventArgs(DataGridView dataGridView, Graphics graphics, Rectangle clipBounds, Rectangle rowBounds, int rowIndex, DataGridViewElementStates rowState, string? errorText, DataGridViewCellStyle inheritedRowStyle, bool isFirstDisplayedRow, bool isLastVisibleRow) { Graphics = graphics; RowBounds = rowBounds; RowIndex = rowIndex; }
    public Graphics Graphics { get; }
    public Rectangle RowBounds { get; }
    public int RowIndex { get; }
}
public delegate void DataGridViewRowPostPaintEventHandler(object? sender, DataGridViewRowPostPaintEventArgs e);
