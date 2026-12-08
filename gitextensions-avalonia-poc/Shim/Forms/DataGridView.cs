using System.ComponentModel;

namespace System.Windows.Forms;

// DataGridView: object model + a simple owner-drawn rendering. Heavy grids (revision graph) are expected to be
// re-implemented natively; this keeps simple grid dialogs working.

public class DataGridViewCellStyle : ICloneable
{
    public DataGridViewCellStyle() { }
    public DataGridViewCellStyle(DataGridViewCellStyle dataGridViewCellStyle) { Alignment = dataGridViewCellStyle.Alignment; BackColor = dataGridViewCellStyle.BackColor; ForeColor = dataGridViewCellStyle.ForeColor; Font = dataGridViewCellStyle.Font; }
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
    public int Width { get; set; } = 100;
    public int MinimumWidth { get; set; } = 5;
    public float FillWeight { get; set; } = 100f;
    public int DisplayIndex { get; set; }
    public int DividerWidth { get; set; }
    public DataGridViewAutoSizeColumnMode AutoSizeMode { get; set; } = DataGridViewAutoSizeColumnMode.NotSet;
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
    public virtual object? FormattedValue => Value;
    public virtual Type? ValueType { get; set; }
    public virtual Type? FormattedValueType => typeof(string);
    public DataGridViewCellStyle Style { get; set; } = new();
    public DataGridViewCellStyle InheritedStyle => Style;
    public bool HasStyle => true;
    public string ToolTipText { get; set; } = "";
    public object? Tag { get; set; }
    public virtual bool ReadOnly { get; set; }
    public virtual bool Selected { get; set; }
    public bool Visible => true;
    public bool Displayed => true;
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
    public int Height { get; set; } = 22;
    public int MinimumHeight { get; set; } = 3;
    public object? DataBoundItem { get; internal set; }
    public string ErrorText { get; set; } = "";
    public DataGridViewRowHeaderCell HeaderCell { get; set; } = new();
    public bool IsNewRow => false;
    public ContextMenuStrip? ContextMenuStrip { get; set; }
    public DataGridViewCellStyle InheritedStyle => DefaultCellStyle;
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
    public virtual DataGridViewElementStates GetState(int rowIndex) => State;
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
    public new int Add(DataGridViewColumn column) { column.Index = Count; column.DataGridView = _owner; column.DisplayIndex = Count; base.Add(column); _owner.Changed(); return column.Index; }
    public int Add(string columnName, string headerText) => Add(new DataGridViewTextBoxColumn { Name = columnName, HeaderText = headerText });
    public new void AddRange(IEnumerable<DataGridViewColumn> columns) { foreach (DataGridViewColumn c in columns) Add(c); }
    public void AddRange(params DataGridViewColumn[] columns) { foreach (DataGridViewColumn c in columns) Add(c); }
    public DataGridViewColumn? this[string columnName] => this.FirstOrDefault(c => c.Name == columnName);
    public bool Contains(string columnName) => this[columnName] is not null;
    public int GetColumnCount(DataGridViewElementStates includeFilter) => Count;
    public int GetColumnsWidth(DataGridViewElementStates includeFilter) => this.Where(c => c.Visible).Sum(c => c.Width);
    public DataGridViewColumn? GetFirstColumn(DataGridViewElementStates includeFilter) => this.FirstOrDefault();
    public DataGridViewColumn? GetLastColumn(DataGridViewElementStates includeFilter, DataGridViewElementStates excludeFilter) => this.LastOrDefault();
    public new void Clear() { base.Clear(); _owner.Changed(); }
}

public class DataGridViewRowCollection : List<DataGridViewRow>
{
    private readonly DataGridView _owner;
    public DataGridViewRowCollection(DataGridView owner) { _owner = owner; }
    public event CollectionChangeEventHandler? CollectionChanged;
    private void Raise(CollectionChangeAction action, object? element) => CollectionChanged?.Invoke(this, new CollectionChangeEventArgs(action, element));
    public new int Add(DataGridViewRow row) { row.Index = Count; row.DataGridView = _owner; foreach (DataGridViewCell c in row.Cells) c.DataGridView = _owner; base.Add(row); _owner.Changed(); Raise(CollectionChangeAction.Add, row); return row.Index; }
    public int Add() { DataGridViewRow r = new() { Height = _owner.RowTemplate.Height }; r.CreateCells(_owner); return Add(r); }
    public int Add(int count) { int last = -1; for (int i = 0; i < count; i++) last = Add(); return last; }
    public int Add(params object?[] values) { DataGridViewRow r = new(); r.CreateCells(_owner, values); return Add(r); }
    public void AddRange(params DataGridViewRow[] rows) { foreach (DataGridViewRow r in rows) Add(r); }
    public new void Clear() { base.Clear(); _owner.Changed(); Raise(CollectionChangeAction.Refresh, null); }
    public new void RemoveAt(int index) { base.RemoveAt(index); for (int i = index; i < Count; i++) this[i].Index = i; _owner.Changed(); }
    public new void Remove(DataGridViewRow row) { if (row.Index >= 0) RemoveAt(row.Index); }
    public int GetRowCount(DataGridViewElementStates includeFilter) => Count;
    public int GetFirstRow(DataGridViewElementStates includeFilter) => Count > 0 ? 0 : -1;
    public int GetLastRow(DataGridViewElementStates includeFilter) => Count - 1;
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
    public void Paint(Rectangle clipBounds, DataGridViewPaintParts paintParts) { }
    public void PaintBackground(Rectangle clipBounds, bool cellsPaintSelectionBackground) => Graphics.FillRectangle(new SolidBrush(CellStyle.BackColor.IsEmpty ? SystemColors.Window : CellStyle.BackColor), CellBounds);
    public void PaintContent(Rectangle clipBounds) => TextRenderer.DrawText(Graphics, FormattedValue?.ToString(), CellStyle.Font, CellBounds, CellStyle.ForeColor.IsEmpty ? SystemColors.WindowText : CellStyle.ForeColor, TextFormatFlags.VerticalCenter);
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
    public DataGridView()
    {
        Columns = new DataGridViewColumnCollection(this);
        Rows = new DataGridViewRowCollection(this);
        BackgroundColor = SystemColors.AppWorkspace;
    }

    protected override Size DefaultSize => new(240, 150);
    public DataGridViewColumnCollection Columns { get; }
    public DataGridViewRowCollection Rows { get; }
    public int RowCount { get => Rows.Count; set { while (Rows.Count < value) Rows.Add(); while (Rows.Count > value) Rows.RemoveAt(Rows.Count - 1); } }
    public int ColumnCount { get => Columns.Count; set { while (Columns.Count < value) Columns.Add(new DataGridViewTextBoxColumn()); } }
    public object? DataSource { get; set; }
    public string DataMember { get; set; } = "";
    public bool AutoGenerateColumns { get; set; } = true;
    public bool AllowUserToAddRows { get; set; } = true;
    public bool AllowUserToDeleteRows { get; set; } = true;
    public bool AllowUserToResizeRows { get; set; } = true;
    public bool AllowUserToResizeColumns { get; set; } = true;
    public bool AllowUserToOrderColumns { get; set; }
    public bool ReadOnly { get; set; }
    public bool MultiSelect { get; set; } = true;
    public bool RowHeadersVisible { get; set; } = true;
    public bool ColumnHeadersVisible { get; set; } = true;
    public int RowHeadersWidth { get; set; } = 41;
    public int ColumnHeadersHeight { get; set; } = 23;
    public bool StandardTab { get; set; }
    public bool ShowCellToolTips { get; set; } = true;
    public bool ShowCellErrors { get; set; }
    public bool ShowRowErrors { get; set; }
    public bool ShowEditingIcon { get; set; }
    public bool VirtualMode { get; set; }
    public bool EnableHeadersVisualStyles { get; set; } = true;
    public Color BackgroundColor { get; set; }
    public Color GridColor { get; set; } = SystemColors.ControlDark;
    public BorderStyle BorderStyle { get; set; } = BorderStyle.FixedSingle;
    public DataGridViewCellBorderStyle CellBorderStyle { get; set; }
    public DataGridViewHeaderBorderStyle ColumnHeadersBorderStyle { get; set; }
    public DataGridViewHeaderBorderStyle RowHeadersBorderStyle { get; set; }
    public DataGridViewSelectionMode SelectionMode { get; set; }
    public DataGridViewEditMode EditMode { get; set; }
    public DataGridViewAutoSizeColumnsMode AutoSizeColumnsMode { get; set; }
    public DataGridViewAutoSizeRowsMode AutoSizeRowsMode { get; set; }
    public DataGridViewColumnHeadersHeightSizeMode ColumnHeadersHeightSizeMode { get; set; }
    public DataGridViewRowHeadersWidthSizeMode RowHeadersWidthSizeMode { get; set; }
    public DataGridViewCellStyle DefaultCellStyle { get; set; } = new();
    public DataGridViewCellStyle ColumnHeadersDefaultCellStyle { get; set; } = new();
    public DataGridViewCellStyle RowHeadersDefaultCellStyle { get; set; } = new();
    public DataGridViewCellStyle RowsDefaultCellStyle { get; set; } = new();
    public DataGridViewCellStyle AlternatingRowsDefaultCellStyle { get; set; } = new();
    public DataGridViewRow RowTemplate { get; set; } = new();
    public ScrollBars ScrollBars { get; set; } = ScrollBars.Both;
    public int FirstDisplayedScrollingRowIndex { get; set; }
    public int FirstDisplayedScrollingColumnIndex { get; set; }
    public int HorizontalScrollingOffset { get; set; }
    public DataGridViewCell? CurrentCell { get; set; }
    public DataGridViewRow? CurrentRow => CurrentCell?.OwningRow;
    public Point CurrentCellAddress => CurrentCell is null ? new Point(-1, -1) : new Point(CurrentCell.ColumnIndex, CurrentCell.RowIndex);
    public DataGridViewSelectedRowCollection SelectedRows { get { DataGridViewSelectedRowCollection c = []; c.AddRange(Rows.Where(r => r.Selected)); return c; } }
    public DataGridViewSelectedCellCollection SelectedCells => [];
    public DataGridViewSelectedColumnCollection SelectedColumns => [];
    public DataGridViewColumn? SortedColumn { get; private set; }
    public SortOrder SortOrder { get; private set; }
    public bool IsCurrentCellInEditMode => false;
    public Control? EditingControl => null;
    public Panel EditingPanel { get; } = new();
    public DataGridViewCell this[int columnIndex, int rowIndex] { get => Rows[rowIndex].Cells[columnIndex]; set => Rows[rowIndex].Cells[columnIndex] = value; }
    public DataGridViewCell this[string columnName, int rowIndex] => Rows[rowIndex].Cells[Columns[columnName]!.Index];
    public int DisplayedRowCount(bool includePartialRow) => Math.Max(0, (Height - ColumnHeadersHeight) / RowTemplate.Height);
    public int DisplayedColumnCount(bool includePartialColumns) => Columns.Count;
    public Rectangle GetCellDisplayRectangle(int columnIndex, int rowIndex, bool cutOverflow) => Rectangle.Empty;
    public Rectangle GetRowDisplayRectangle(int rowIndex, bool cutOverflow) => new(0, ColumnHeadersHeight + rowIndex * RowTemplate.Height, Width, RowTemplate.Height);
    public Rectangle GetColumnDisplayRectangle(int columnIndex, bool cutOverflow) => Rectangle.Empty;
    public HitTestInfo HitTest(int x, int y) => new();
    public void ClearSelection() { foreach (DataGridViewRow r in Rows) r.Selected = false; }
    public void SelectAll() { foreach (DataGridViewRow r in Rows) r.Selected = true; }
    public void Sort(DataGridViewColumn dataGridViewColumn, ListSortDirection direction) { SortedColumn = dataGridViewColumn; SortOrder = direction == ListSortDirection.Ascending ? SortOrder.Ascending : SortOrder.Descending; }
    public void Sort(IComparer comparer) { }
    public void AutoResizeColumns() { }
    public void AutoResizeColumns(DataGridViewAutoSizeColumnsMode autoSizeColumnsMode) { }
    public void AutoResizeColumn(int columnIndex) { }
    public void AutoResizeColumn(int columnIndex, DataGridViewAutoSizeColumnMode autoSizeColumnMode) { }
    public void AutoResizeRows() { }
    public void AutoResizeColumnHeadersHeight() { }
    public void InvalidateRow(int rowIndex) => Invalidate();
    public void UpdateCellValue(int columnIndex, int rowIndex) => Invalidate();
    public void InvalidateCell(int columnIndex, int rowIndex) => Invalidate();
    public void InvalidateCell(DataGridViewCell cell) => Invalidate();
    public void InvalidateColumn(int columnIndex) => Invalidate();
    public void UpdateRowHeightInfo(int rowIndex, bool updateToEnd) { }
    public bool BeginEdit(bool selectAll) => false;
    public bool EndEdit() => true;
    public bool CancelEdit() => true;
    public bool CommitEdit(DataGridViewDataErrorContexts context) => true;
    public void NotifyCurrentCellDirty(bool dirty) { }
    public void BeginInit() { }
    public void EndInit() { }
    internal void Changed() => Invalidate();

    /// <summary>WinForms Fill mode: columns with AutoSizeMode.Fill share the width left by the other columns.</summary>
    private void ApplyFillColumnWidths()
    {
        List<DataGridViewColumn> fill = Columns.Where(c => c.Visible && (c.AutoSizeMode == DataGridViewAutoSizeColumnMode.Fill || (c.AutoSizeMode == DataGridViewAutoSizeColumnMode.NotSet && AutoSizeColumnsMode == DataGridViewAutoSizeColumnsMode.Fill))).ToList();
        if (fill.Count == 0) return;
        int fixedWidth = Columns.Where(c => c.Visible && !fill.Contains(c)).Sum(c => c.Width) + (RowHeadersVisible ? RowHeadersWidth : 0);
        int available = Math.Max(0, ClientSize.Width - fixedWidth - 2);
        float total = fill.Sum(c => c.FillWeight);
        foreach (DataGridViewColumn c in fill) c.Width = Math.Max(c.MinimumWidth, (int)(available * c.FillWeight / Math.Max(1f, total)));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.FillRectangle(new SolidBrush(SystemColors.Window), ClientRectangle);
        int x0 = RowHeadersVisible ? RowHeadersWidth : 0;
        int y = 0;
        Font font = Font;
        if (ColumnHeadersVisible)
        {
            int x = x0;
            g.FillRectangle(new SolidBrush(SystemColors.Control), new Rectangle(0, 0, Width, ColumnHeadersHeight));
            foreach (DataGridViewColumn c in Columns.Where(c => c.Visible))
            {
                TextRenderer.DrawText(g, c.HeaderText, font, new Rectangle(x + 4, 0, c.Width - 4, ColumnHeadersHeight), SystemColors.ControlText, TextFormatFlags.VerticalCenter);
                g.DrawLine(new Pen(GridColor), x + c.Width - 1, 0, x + c.Width - 1, ColumnHeadersHeight);
                x += c.Width;
            }
            y = ColumnHeadersHeight;
        }
        ApplyFillColumnWidths();
        for (int ri = Math.Max(0, FirstDisplayedScrollingRowIndex); ri < Rows.Count; ri++)
        {
            DataGridViewRow r = Rows[ri];
            if (!r.Visible) continue;
            int x = x0;
            if (r.Selected) g.FillRectangle(new SolidBrush(SystemColors.Highlight), new Rectangle(x0, y, Width, r.Height));
            for (int i = 0; i < Columns.Count && i < r.Cells.Count; i++)
            {
                DataGridViewColumn c = Columns[i];
                if (!c.Visible) continue;
                Rectangle cell = new(x, y, c.Width, r.Height);
                DataGridViewCellPaintingEventArgs pe = new(this, g, e.ClipRectangle, cell, r.Index, i, DataGridViewElementStates.Visible, r.Cells[i].Value, r.Cells[i].FormattedValue, null, c.DefaultCellStyle, null, DataGridViewPaintParts.All);
                OnCellPainting(pe);
                if (!pe.Handled)
                {
                    TextRenderer.DrawText(g, r.Cells[i].FormattedValue?.ToString(), font, new Rectangle(x + 4, y, c.Width - 4, r.Height), r.Selected ? SystemColors.HighlightText : SystemColors.WindowText, TextFormatFlags.VerticalCenter);
                }
                x += c.Width;
            }
            y += r.Height;
            if (y > Height) break;
        }
        g.DrawRectangle(new Pen(SystemColors.ControlDark), new Rectangle(0, 0, Width - 1, Height - 1));
        base.OnPaint(e);
    }

    public sealed class HitTestInfo
    {
        public static readonly HitTestInfo Nowhere = new();
        public int ColumnIndex { get; } = -1;
        public int RowIndex { get; } = -1;
        public DataGridViewHitTestType Type { get; }
        public int ColumnX => 0;
        public int RowY => 0;
    }

    protected virtual void OnCellPainting(DataGridViewCellPaintingEventArgs e) => CellPainting?.Invoke(this, e);
    protected virtual void OnCellFormatting(DataGridViewCellFormattingEventArgs e) => CellFormatting?.Invoke(this, e);
    protected virtual void OnCellMouseDown(DataGridViewCellMouseEventArgs e) => CellMouseDown?.Invoke(this, e);
    protected virtual void OnCellMouseClick(DataGridViewCellMouseEventArgs e) => CellMouseClick?.Invoke(this, e);
    protected virtual void OnCellMouseDoubleClick(DataGridViewCellMouseEventArgs e) => CellMouseDoubleClick?.Invoke(this, e);
    protected virtual void OnCellMouseMove(DataGridViewCellMouseEventArgs e) => CellMouseMove?.Invoke(this, e);
    protected virtual void OnSelectionChanged(EventArgs e) => SelectionChanged?.Invoke(this, e);
    protected virtual void OnColumnWidthChanged(DataGridViewColumnEventArgs e) => ColumnWidthChanged?.Invoke(this, e);
    protected virtual void OnRowPrePaint(DataGridViewRowPrePaintEventArgs e) => RowPrePaint?.Invoke(this, e);
    public event DataGridViewCellPaintingEventHandler? CellPainting;
    public event DataGridViewCellFormattingEventHandler? CellFormatting;
    public event DataGridViewCellMouseEventHandler? CellMouseDown;
    public event DataGridViewCellMouseEventHandler? CellMouseUp;
    public event DataGridViewCellMouseEventHandler? CellMouseClick;
    public event DataGridViewCellMouseEventHandler? CellMouseDoubleClick;
    public event DataGridViewCellMouseEventHandler? CellMouseMove;
    public event DataGridViewCellMouseEventHandler? ColumnHeaderMouseClick;
    public event DataGridViewCellEventHandler? CellMouseEnter;
    public event DataGridViewCellEventHandler? CellMouseLeave;
    public event DataGridViewCellEventHandler? CellClick;
    public event DataGridViewCellEventHandler? CellDoubleClick;
    public event DataGridViewCellEventHandler? CellContentClick;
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
