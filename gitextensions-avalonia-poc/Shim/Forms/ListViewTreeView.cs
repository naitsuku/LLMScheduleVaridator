using System.ComponentModel;

namespace System.Windows.Forms;

// ListView / TreeView: object model + simple owner-drawn rendering (details view / indented tree).
// File lists and the repository tree in Git Extensions are expected to get native Avalonia views later.

public class ColumnHeader : Component, ICloneable
{
    public ColumnHeader() { }
    public ColumnHeader(string imageKey) { ImageKey = imageKey; }
    public ColumnHeader(int imageIndex) { ImageIndex = imageIndex; }
    public string Name { get; set; } = "";
    public string Text { get; set; } = "";
    public int Width { get; set; } = 60;
    public HorizontalAlignment TextAlign { get; set; }
    public int DisplayIndex { get; set; }
    public int ImageIndex { get; set; } = -1;
    public string ImageKey { get; set; } = "";
    public int Index => ListView?.Columns.IndexOf(this) ?? -1;
    public ListView? ListView { get; internal set; }
    public object? Tag { get; set; }
    public void AutoResize(ColumnHeaderAutoResizeStyle headerAutoResize) { }
    public object Clone() => MemberwiseClone();
}

public class ListViewItem : ICloneable
{
    public ListViewItem() { SubItems = new ListViewSubItemCollection(this); SubItems.Add(new ListViewSubItem(this, "")); }
    public ListViewItem(string? text) : this() { Text = text ?? ""; }
    public ListViewItem(string? text, int imageIndex) : this(text) { ImageIndex = imageIndex; }
    public ListViewItem(string? text, string? imageKey) : this(text) { ImageKey = imageKey ?? ""; }
    public ListViewItem(string?[]? items) : this() { if (items is { Length: > 0 }) { Text = items[0] ?? ""; foreach (string? s in items.Skip(1)) SubItems.Add(s); } }
    public ListViewItem(string?[]? items, int imageIndex) : this(items) { ImageIndex = imageIndex; }
    public ListViewItem(string?[]? items, string? imageKey) : this(items) { ImageKey = imageKey ?? ""; }
    public ListViewItem(ListViewGroup? group) : this() { Group = group; }
    public ListViewItem(string? text, ListViewGroup? group) : this(text) { Group = group; }
    public ListViewItem(string?[]? items, ListViewGroup? group) : this(items) { Group = group; }
    public ListViewItem(ListViewSubItem[] subItems, int imageIndex) : this() { SubItems.Clear(); foreach (ListViewSubItem s in subItems) SubItems.Add(s); ImageIndex = imageIndex; }
    public string Text { get => SubItems[0].Text; set { SubItems[0].Text = value ?? ""; ListView?.Invalidate(); } }
    public string Name { get; set; } = "";
    public object? Tag { get; set; }
    public int ImageIndex { get; set; } = -1;
    public string ImageKey { get; set; } = "";
    public int StateImageIndex { get; set; } = -1;
    public bool Checked { get; set; }
    public bool Selected { get => ListView?.IsSelected(this) ?? false; set => ListView?.SetSelected(this, value); }
    public bool Focused { get; set; }
    public ListViewGroup? Group { get; set { field?.Items.RemoveInternal(this); field = value; value?.Items.AddInternal(this); } }
    public int Index => ListView?.Items.IndexOf(this) ?? -1;
    public ListView? ListView { get; internal set; }
    public Color ForeColor { get; set; } = SystemColors.WindowText;
    public Color BackColor { get; set; } = SystemColors.Window;
    public Font? Font { get; set; }
    public string ToolTipText { get; set; } = "";
    public int IndentCount { get; set; }
    public bool UseItemStyleForSubItems { get; set; } = true;
    public Point Position { get; set; }
    public Rectangle Bounds => ListView?.GetItemRect(Index) ?? Rectangle.Empty;
    public ListViewSubItemCollection SubItems { get; }
    public ImageList? ImageList => ListView?.SmallImageList;
    public void EnsureVisible() { }
    public void Remove() => ListView?.Items.Remove(this);
    public void BeginEdit() { }
    public Rectangle GetBounds(ItemBoundsPortion portion) => Bounds;
    public ListViewSubItem? GetSubItemAt(int x, int y) => null;
    public virtual object Clone() => MemberwiseClone();
    public override string ToString() => $"ListViewItem: {{{Text}}}";

    public class ListViewSubItem
    {
        public ListViewSubItem() { }
        public ListViewSubItem(ListViewItem? owner, string? text) { Text = text ?? ""; }
        public ListViewSubItem(ListViewItem? owner, string? text, Color foreColor, Color backColor, Font font) : this(owner, text) { ForeColor = foreColor; BackColor = backColor; Font = font; }
        public string Text { get; set; } = "";
        public string Name { get; set; } = "";
        public object? Tag { get; set; }
        public Color ForeColor { get; set; } = SystemColors.WindowText;
        public Color BackColor { get; set; } = SystemColors.Window;
        public Font? Font { get; set; }
        public Rectangle Bounds => Rectangle.Empty;
        public void ResetStyle() { }
    }

    public class ListViewSubItemCollection : List<ListViewSubItem>
    {
        private readonly ListViewItem _owner;
        public ListViewSubItemCollection(ListViewItem owner) { _owner = owner; }
        public ListViewSubItem Add(string? text) { ListViewSubItem s = new(_owner, text); base.Add(s); return s; }
        public ListViewSubItem Add(string? text, Color foreColor, Color backColor, Font font) { ListViewSubItem s = new(_owner, text, foreColor, backColor, font); base.Add(s); return s; }
        public void AddRange(string?[] items) { foreach (string? s in items) Add(s); }
        public ListViewSubItem? this[string key] => this.FirstOrDefault(s => s.Name == key);
    }
}

public sealed class ListViewGroup
{
    public ListViewGroup() { Items = new ListViewGroupItemCollection(); }
    public ListViewGroup(string? header) : this() { Header = header ?? ""; }
    public ListViewGroup(string? key, string? headerText) : this(headerText) { Name = key; }
    public ListViewGroup(string? header, HorizontalAlignment headerAlignment) : this(header) { HeaderAlignment = headerAlignment; }
    public string Header { get; set; } = "";
    public string? Name { get; set; }
    public string? Footer { get; set; }
    public string? Subtitle { get; set; }
    public string? TaskLink { get; set; }
    public HorizontalAlignment HeaderAlignment { get; set; }
    public ListViewGroupCollapsedState CollapsedState { get; set; }
    public object? Tag { get; set; }
    public int TitleImageIndex { get; set; } = -1;
    public string? TitleImageKey { get; set; }
    public ListViewGroupItemCollection Items { get; }
    public ListView? ListView { get; internal set; }
    public override string ToString() => Header;

    public sealed class ListViewGroupItemCollection : List<ListViewItem>
    {
        internal void AddInternal(ListViewItem i) { if (!Contains(i)) base.Add(i); }
        internal void RemoveInternal(ListViewItem i) => base.Remove(i);
        public new void Add(ListViewItem i) => i.Group = this.FirstOrDefault()?.Group;
    }
}

public class ListView : Control
{
    private readonly HashSet<ListViewItem> _selected = [];
    private int _topIndex;
    public ListView()
    {
        Items = new ListViewItemCollection(this);
        Columns = new ColumnHeaderCollection(this);
        Groups = new ListViewGroupCollection(this);
        SelectedItems = new SelectedListViewItemCollection(this);
        SelectedIndices = new SelectedIndexCollection(this);
        CheckedItems = new CheckedListViewItemCollection(this);
        BackColor = SystemColors.Window;
    }
    protected override Size DefaultSize => new(121, 97);
    public ListViewItemCollection Items { get; }
    public ColumnHeaderCollection Columns { get; }
    public ListViewGroupCollection Groups { get; }
    public SelectedListViewItemCollection SelectedItems { get; }
    public SelectedIndexCollection SelectedIndices { get; }
    public CheckedListViewItemCollection CheckedItems { get; }
    public View View { get; set; } = View.LargeIcon;
    public bool FullRowSelect { get; set; }
    public bool GridLines { get; set; }
    public bool MultiSelect { get; set; } = true;
    public bool HideSelection { get; set; } = true;
    public bool HoverSelection { get; set; }
    public bool HotTracking { get; set; }
    public bool LabelEdit { get; set; }
    public bool LabelWrap { get; set; } = true;
    public bool CheckBoxes { get; set; }
    public bool ShowGroups { get; set; } = true;
    public bool ShowItemToolTips { get; set; }
    public bool OwnerDraw { get; set; }
    public bool Scrollable { get; set; } = true;
    public bool UseCompatibleStateImageBehavior { get; set; } = true;
    public bool VirtualMode { get; set; }
    public int VirtualListSize { get; set; }
    public bool AllowColumnReorder { get; set; }
    public bool AutoArrange { get; set; } = true;
    public BorderStyle BorderStyle { get; set; } = BorderStyle.Fixed3D;
    public ColumnHeaderStyle HeaderStyle { get; set; } = ColumnHeaderStyle.Clickable;
    public SortOrder Sorting { get; set; }
    public IComparer? ListViewItemSorter { get; set; }
    public ListViewAlignment Alignment { get; set; }
    public ImageList? SmallImageList { get; set; }
    public ImageList? LargeImageList { get; set; }
    public ImageList? StateImageList { get; set; }
    public Size TileSize { get; set; }
    public ListViewItem? FocusedItem { get; set; }
    public ListViewItem? TopItem { get => _topIndex < Items.Count ? Items[_topIndex] : null; set => _topIndex = value?.Index ?? 0; }
    public ListViewInsertionMark InsertionMark { get; } = new();
    public void BeginUpdate() { }
    public void EndUpdate() => Invalidate();
    public void Clear() { Items.Clear(); Columns.Clear(); }
    public void Sort() { }
    public void ArrangeIcons() { }
    public void AutoResizeColumns(ColumnHeaderAutoResizeStyle headerAutoResize) { }
    public void AutoResizeColumn(int columnIndex, ColumnHeaderAutoResizeStyle headerAutoResize) { }
    public void EnsureVisible(int index) { }
    public void RedrawItems(int startIndex, int endIndex, bool invalidateOnly) => Invalidate();
    public ListViewItem? GetItemAt(int x, int y) => HitTest(x, y).Item;
    public ListViewItem? FindItemWithText(string text) => Items.Cast<ListViewItem>().FirstOrDefault(i => i.Text.StartsWith(text, StringComparison.OrdinalIgnoreCase));
    public ListViewItem? FindItemWithText(string text, bool includeSubItemsInSearch, int startIndex) => FindItemWithText(text);
    public ListViewHitTestInfo HitTest(Point point) => HitTest(point.X, point.Y);
    public ListViewHitTestInfo HitTest(int x, int y)
    {
        int idx = _topIndex + (y - HeaderHeight) / RowHeight;
        ListViewItem? item = y >= HeaderHeight && idx >= 0 && idx < Items.Count ? Items[idx] : null;
        return new ListViewHitTestInfo(item, item?.SubItems[0], item is null ? ListViewHitTestLocations.None : ListViewHitTestLocations.Label);
    }
    internal Rectangle GetItemRectOrEmpty(int index) => index >= 0 ? GetItemRect(index) : Rectangle.Empty;
    public Rectangle GetItemRect(int index) => new(0, HeaderHeight + (index - _topIndex) * RowHeight, Width, RowHeight);
    public Rectangle GetItemRect(int index, ItemBoundsPortion portion) => GetItemRect(index);

    internal int RowHeight => Math.Max(Font.Height + 4, SmallImageList?.ImageSize.Height + 2 ?? 0);
    internal int HeaderHeight => View == View.Details && HeaderStyle != ColumnHeaderStyle.None ? Font.Height + 8 : 0;
    internal bool IsSelected(ListViewItem i) => _selected.Contains(i);
    internal void SetSelected(ListViewItem i, bool value)
    {
        if (value) { if (!MultiSelect) _selected.Clear(); if (!_selected.Add(i)) return; }
        else if (!_selected.Remove(i)) return;
        ItemSelectionChanged?.Invoke(this, new ListViewItemSelectionChangedEventArgs(i, i.Index, value));
        OnSelectedIndexChanged(EventArgs.Empty);
        Invalidate();
    }
    internal void ClearSelectionInternal() => _selected.Clear();

    protected override void OnMouseDown(MouseEventArgs e)
    {
        Focus();
        ListViewItem? item = HitTest(e.Location).Item;
        if (item is not null)
        {
            if ((ModifierKeys & Keys.Control) == 0 || !MultiSelect) { foreach (ListViewItem s in _selected.ToArray()) if (s != item) SetSelected(s, false); }
            SetSelected(item, true);
            FocusedItem = item;
        }
        base.OnMouseDown(e);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        _topIndex = Math.Clamp(_topIndex - Math.Sign(e.Delta) * 3, 0, Math.Max(0, Items.Count - 1));
        Invalidate();
        base.OnMouseWheel(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.FillRectangle(new SolidBrush(BackColor), ClientRectangle);
        int y = 0;
        int[] widths = View == View.Details && Columns.Count > 0 ? Columns.Cast<ColumnHeader>().Select(c => c.Width).ToArray() : [Width];
        if (HeaderHeight > 0)
        {
            g.FillRectangle(new SolidBrush(SystemColors.Control), new Rectangle(0, 0, Width, HeaderHeight));
            int x = 0;
            for (int i = 0; i < Columns.Count; i++)
            {
                TextRenderer.DrawText(g, Columns[i].Text, Font, new Rectangle(x + 4, 0, widths[i] - 4, HeaderHeight), SystemColors.ControlText, TextFormatFlags.VerticalCenter);
                g.DrawLine(new Pen(SystemColors.ControlDark), x + widths[i] - 1, 2, x + widths[i] - 1, HeaderHeight - 2);
                x += widths[i];
            }
            y = HeaderHeight;
        }
        IEnumerable<ListViewItem> ordered = ShowGroups && Groups.Count > 0
            ? Groups.Cast<ListViewGroup>().SelectMany(gr => gr.Items).Concat(Items.Cast<ListViewItem>().Where(i => i.Group is null))
            : Items.Cast<ListViewItem>();
        ListViewGroup? lastGroup = null;
        foreach (ListViewItem item in ordered.Skip(_topIndex))
        {
            if (ShowGroups && item.Group is { } grp && grp != lastGroup)
            {
                lastGroup = grp;
                TextRenderer.DrawText(g, grp.Header, new Font(Font, FontStyle.Bold), new Rectangle(4, y, Width, RowHeight), Color.FromArgb(0x1E, 0x39, 0x87), TextFormatFlags.VerticalCenter);
                y += RowHeight;
            }
            Rectangle row = new(0, y, Width, RowHeight);
            bool sel = IsSelected(item);
            DrawListViewItemEventArgs de = new(g, item, row, item.Index, sel ? ListViewItemStates.Selected : 0);
            if (OwnerDraw) { DrawItem?.Invoke(this, de); }
            if (!OwnerDraw || de.DrawDefault)
            {
                if (sel) g.FillRectangle(new SolidBrush(Focused ? SystemColors.Highlight : Color.FromArgb(0xCC, 0xE8, 0xFF)), FullRowSelect ? row : new Rectangle(0, y, widths[0], RowHeight));
                int x = 4 + item.IndentCount * 16;
                if (SmallImageList is { } il && (item.ImageIndex >= 0 || !string.IsNullOrEmpty(item.ImageKey)))
                {
                    Image? img = item.ImageIndex >= 0 && item.ImageIndex < il.Images.Count ? il.Images[item.ImageIndex] : il.Images[item.ImageKey];
                    if (img is not null) g.DrawImage(img, x, y + (RowHeight - 16) / 2, 16, 16);
                    x += 20;
                }
                int cx = 0;
                for (int i = 0; i < widths.Length && i < item.SubItems.Count; i++)
                {
                    Color fc = sel && Focused ? SystemColors.HighlightText : item.ForeColor;
                    Rectangle cell = new(i == 0 ? x : cx + 4, y, widths[i] - (i == 0 ? x - cx : 4), RowHeight);
                    TextRenderer.DrawText(g, item.SubItems[i].Text, item.Font ?? Font, cell, fc, TextFormatFlags.VerticalCenter);
                    cx += widths[i];
                }
            }
            y += RowHeight;
            if (y > Height) break;
        }
        if (BorderStyle != BorderStyle.None) g.DrawRectangle(new Pen(Color.FromArgb(0xAD, 0xAD, 0xAD)), new Rectangle(0, 0, Width - 1, Height - 1));
        base.OnPaint(e);
    }

    protected virtual void OnSelectedIndexChanged(EventArgs e) => SelectedIndexChanged?.Invoke(this, e);
    protected virtual void OnDrawItem(DrawListViewItemEventArgs e) => DrawItem?.Invoke(this, e);
    protected virtual void OnDrawSubItem(DrawListViewSubItemEventArgs e) => DrawSubItem?.Invoke(this, e);
    protected virtual void OnDrawColumnHeader(DrawListViewColumnHeaderEventArgs e) => DrawColumnHeader?.Invoke(this, e);
    protected virtual void OnItemDrag(ItemDragEventArgs e) => ItemDrag?.Invoke(this, e);
    protected virtual void OnColumnClick(ColumnClickEventArgs e) => ColumnClick?.Invoke(this, e);
    public event EventHandler? SelectedIndexChanged;
    public event ListViewItemSelectionChangedEventHandler? ItemSelectionChanged;
    public event DrawListViewItemEventHandler? DrawItem;
    public event DrawListViewSubItemEventHandler? DrawSubItem;
    public event DrawListViewColumnHeaderEventHandler? DrawColumnHeader;
    public event ItemDragEventHandler? ItemDrag;
    public event ColumnClickEventHandler? ColumnClick;
    public event ItemCheckEventHandler? ItemCheck;
    public event ItemCheckedEventHandler? ItemChecked;
    public event ListViewItemMouseHoverEventHandler? ItemMouseHover;
    public event LabelEditEventHandler? AfterLabelEdit;
    public event LabelEditEventHandler? BeforeLabelEdit;
    public event RetrieveVirtualItemEventHandler? RetrieveVirtualItem;
    public event ColumnWidthChangedEventHandler? ColumnWidthChanged;
    public event ColumnWidthChangingEventHandler? ColumnWidthChanging;
    public event ListViewGroupEventHandler? GroupCollapsedStateChanged;
    public event EventHandler? ItemActivate;
    public event EventHandler<ListViewGroupEventArgs>? GroupTaskLinkClick;
    public ItemActivation Activation { get; set; }

    public class ListViewItemCollection : IList
    {
        private readonly ListView _owner;
        private readonly List<ListViewItem> _items = [];
        public ListViewItemCollection(ListView owner) { _owner = owner; }
        public int Count => _items.Count;
        public bool IsReadOnly => false;
        public virtual ListViewItem this[int index] { get => _items[index]; set { _items[index] = value; value.ListView = _owner; _owner.Invalidate(); } }
        public virtual ListViewItem? this[string key] => _items.FirstOrDefault(i => i.Name == key);
        public virtual ListViewItem Add(ListViewItem value) { value.ListView = _owner; _items.Add(value); _owner.Invalidate(); return value; }
        public virtual ListViewItem Add(string? text) => Add(new ListViewItem(text));
        public virtual ListViewItem Add(string? text, int imageIndex) => Add(new ListViewItem(text, imageIndex));
        public virtual ListViewItem Add(string? text, string? imageKey) => Add(new ListViewItem(text, imageKey));
        public virtual ListViewItem Add(string? key, string? text, int imageIndex) => Add(new ListViewItem(text, imageIndex) { Name = key ?? "" });
        public virtual ListViewItem Add(string? key, string? text, string? imageKey) => Add(new ListViewItem(text, imageKey) { Name = key ?? "" });
        public void AddRange(ListViewItem[] items) { foreach (ListViewItem i in items) { i.ListView = _owner; _items.Add(i); } _owner.Invalidate(); }
        public void AddRange(ListViewItemCollection items) => AddRange(items.Cast<ListViewItem>().ToArray());
        public ListViewItem Insert(int index, ListViewItem item) { item.ListView = _owner; _items.Insert(index, item); _owner.Invalidate(); return item; }
        public ListViewItem Insert(int index, string? text) => Insert(index, new ListViewItem(text));
        public virtual void Remove(ListViewItem item) { _items.Remove(item); item.Group = null; _owner._selected.Remove(item); item.ListView = null; _owner.Invalidate(); }
        public virtual void RemoveAt(int index) => Remove(_items[index]);
        public virtual void RemoveByKey(string key) { if (this[key] is { } i) Remove(i); }
        public virtual void Clear() { foreach (ListViewItem i in _items) { i.ListView = null; i.Group = null; } _items.Clear(); _owner._selected.Clear(); _owner.Invalidate(); }
        public bool Contains(ListViewItem item) => _items.Contains(item);
        public virtual bool ContainsKey(string key) => this[key] is not null;
        public int IndexOf(ListViewItem item) => _items.IndexOf(item);
        public virtual int IndexOfKey(string key) => this[key] is { } i ? IndexOf(i) : -1;
        public ListViewItem[] Find(string key, bool searchAllSubItems) => _items.Where(i => i.Name == key).ToArray();
        public void CopyTo(Array dest, int index) => ((ICollection)_items).CopyTo(dest, index);
        public IEnumerator GetEnumerator() => _items.ToArray().GetEnumerator();
        int IList.Add(object? item) { Add((ListViewItem)item!); return Count - 1; }
        bool IList.Contains(object? item) => item is ListViewItem i && Contains(i);
        int IList.IndexOf(object? item) => item is ListViewItem i ? IndexOf(i) : -1;
        void IList.Insert(int index, object? item) => Insert(index, (ListViewItem)item!);
        void IList.Remove(object? item) { if (item is ListViewItem i) Remove(i); }
        bool IList.IsFixedSize => false;
        object? IList.this[int index] { get => this[index]; set => this[index] = (ListViewItem)value!; }
        bool ICollection.IsSynchronized => false;
        object ICollection.SyncRoot => this;
    }

    public class ColumnHeaderCollection : List<ColumnHeader>
    {
        private readonly ListView _owner;
        public ColumnHeaderCollection(ListView owner) { _owner = owner; }
        public new void Add(ColumnHeader c) { c.ListView = _owner; base.Add(c); }
        public ColumnHeader Add(string? text) { ColumnHeader c = new() { Text = text ?? "" }; Add(c); return c; }
        public ColumnHeader Add(string? text, int width) { ColumnHeader c = new() { Text = text ?? "", Width = width }; Add(c); return c; }
        public ColumnHeader Add(string? text, int width, HorizontalAlignment textAlign) { ColumnHeader c = new() { Text = text ?? "", Width = width, TextAlign = textAlign }; Add(c); return c; }
        public ColumnHeader Add(string? key, string? text) { ColumnHeader c = new() { Name = key ?? "", Text = text ?? "" }; Add(c); return c; }
        public ColumnHeader Add(string? key, string? text, int width) { ColumnHeader c = new() { Name = key ?? "", Text = text ?? "", Width = width }; Add(c); return c; }
        public void AddRange(params ColumnHeader[] values) { foreach (ColumnHeader c in values) Add(c); }
        public ColumnHeader? this[string key] => this.FirstOrDefault(c => c.Name == key);
        public bool ContainsKey(string key) => this[key] is not null;
        public int IndexOfKey(string key) => this[key] is { } c ? IndexOf(c) : -1;
        public void RemoveByKey(string key) { if (this[key] is { } c) Remove(c); }
    }

    public class ListViewGroupCollectionBase : List<ListViewGroup> { }

    public class SelectedListViewItemCollection : IList
    {
        private readonly ListView _owner;
        public SelectedListViewItemCollection(ListView owner) { _owner = owner; }
        private List<ListViewItem> Items => _owner.Items.Cast<ListViewItem>().Where(_owner._selected.Contains).ToList();
        public int Count => _owner._selected.Count;
        public ListViewItem this[int index] => Items[index];
        public ListViewItem? this[string key] => Items.FirstOrDefault(i => i.Name == key);
        public bool Contains(ListViewItem item) => _owner._selected.Contains(item);
        public int IndexOf(ListViewItem item) => Items.IndexOf(item);
        public void Clear() { foreach (ListViewItem i in _owner._selected.ToArray()) _owner.SetSelected(i, false); }
        public void CopyTo(Array dest, int index) => ((ICollection)Items).CopyTo(dest, index);
        public IEnumerator GetEnumerator() => Items.GetEnumerator();
        int IList.Add(object? value) => throw new NotSupportedException();
        bool IList.Contains(object? value) => value is ListViewItem i && Contains(i);
        int IList.IndexOf(object? value) => value is ListViewItem i ? IndexOf(i) : -1;
        void IList.Insert(int index, object? value) => throw new NotSupportedException();
        void IList.Remove(object? value) => throw new NotSupportedException();
        void IList.RemoveAt(int index) => throw new NotSupportedException();
        bool IList.IsFixedSize => true;
        bool IList.IsReadOnly => true;
        object? IList.this[int index] { get => this[index]; set => throw new NotSupportedException(); }
        bool ICollection.IsSynchronized => false;
        object ICollection.SyncRoot => this;
    }

    public class SelectedIndexCollection : IEnumerable
    {
        private readonly ListView _owner;
        public SelectedIndexCollection(ListView owner) { _owner = owner; }
        private List<int> Indices => _owner._selected.Select(i => i.Index).Order().ToList();
        public int Count => _owner._selected.Count;
        public int this[int index] => Indices[index];
        public bool Contains(int selectedIndex) => Indices.Contains(selectedIndex);
        public int Add(int itemIndex) { _owner.SetSelected(_owner.Items[itemIndex], true); return Count; }
        public void Clear() => _owner.SelectedItems.Clear();
        public void Remove(int itemIndex) => _owner.SetSelected(_owner.Items[itemIndex], false);
        public IEnumerator GetEnumerator() => Indices.GetEnumerator();
    }

    public class CheckedListViewItemCollection : IEnumerable
    {
        private readonly ListView _owner;
        public CheckedListViewItemCollection(ListView owner) { _owner = owner; }
        private List<ListViewItem> Items => _owner.Items.Cast<ListViewItem>().Where(i => i.Checked).ToList();
        public int Count => Items.Count;
        public ListViewItem this[int index] => Items[index];
        public IEnumerator GetEnumerator() => Items.GetEnumerator();
    }
}

public class ListViewGroupCollection : IList
{
    private readonly ListView _owner;
    private readonly List<ListViewGroup> _groups = [];
    internal ListViewGroupCollection(ListView owner) { _owner = owner; }
    public int Count => _groups.Count;
    public ListViewGroup this[int index] { get => _groups[index]; set => _groups[index] = value; }
    public ListViewGroup? this[string key] => _groups.FirstOrDefault(g => g.Name == key);
    public int Add(ListViewGroup group) { group.ListView = _owner; _groups.Add(group); return _groups.Count - 1; }
    public ListViewGroup Add(string? key, string? headerText) { ListViewGroup g = new(key, headerText); Add(g); return g; }
    public void AddRange(ListViewGroup[] groups) { foreach (ListViewGroup g in groups) Add(g); }
    public void Insert(int index, ListViewGroup group) { group.ListView = _owner; _groups.Insert(index, group); }
    public void Remove(ListViewGroup group) => _groups.Remove(group);
    public void RemoveAt(int index) => _groups.RemoveAt(index);
    public void Clear() => _groups.Clear();
    public bool Contains(ListViewGroup value) => _groups.Contains(value);
    public int IndexOf(ListViewGroup value) => _groups.IndexOf(value);
    public void CopyTo(Array array, int index) => ((ICollection)_groups).CopyTo(array, index);
    public IEnumerator GetEnumerator() => _groups.ToArray().GetEnumerator();
    int IList.Add(object? value) => Add((ListViewGroup)value!);
    bool IList.Contains(object? value) => value is ListViewGroup g && Contains(g);
    int IList.IndexOf(object? value) => value is ListViewGroup g ? IndexOf(g) : -1;
    void IList.Insert(int index, object? value) => Insert(index, (ListViewGroup)value!);
    void IList.Remove(object? value) { if (value is ListViewGroup g) Remove(g); }
    bool IList.IsFixedSize => false;
    bool IList.IsReadOnly => false;
    object? IList.this[int index] { get => this[index]; set => this[index] = (ListViewGroup)value!; }
    bool ICollection.IsSynchronized => false;
    object ICollection.SyncRoot => this;
}

public class ListViewInsertionMark { public int Index { get; set; } = -1; public bool AppearsAfterItem { get; set; } public Color Color { get; set; } }
public class ListViewHitTestInfo
{
    public ListViewHitTestInfo(ListViewItem? hitItem, ListViewItem.ListViewSubItem? hitSubItem, ListViewHitTestLocations hitLocation) { Item = hitItem; SubItem = hitSubItem; Location = hitLocation; }
    public ListViewItem? Item { get; }
    public ListViewItem.ListViewSubItem? SubItem { get; }
    public ListViewHitTestLocations Location { get; }
}
public class ListViewItemSelectionChangedEventArgs : EventArgs
{
    public ListViewItemSelectionChangedEventArgs(ListViewItem? item, int itemIndex, bool isSelected) { Item = item; ItemIndex = itemIndex; IsSelected = isSelected; }
    public ListViewItem? Item { get; }
    public int ItemIndex { get; }
    public bool IsSelected { get; }
}
public delegate void ListViewItemSelectionChangedEventHandler(object? sender, ListViewItemSelectionChangedEventArgs e);
public class DrawListViewItemEventArgs : EventArgs
{
    public DrawListViewItemEventArgs(Graphics graphics, ListViewItem? item, Rectangle bounds, int itemIndex, ListViewItemStates state) { Graphics = graphics; Item = item; Bounds = bounds; ItemIndex = itemIndex; State = state; }
    public Graphics Graphics { get; }
    public ListViewItem? Item { get; }
    public Rectangle Bounds { get; }
    public int ItemIndex { get; }
    public ListViewItemStates State { get; }
    public bool DrawDefault { get; set; }
    public void DrawBackground() => Graphics.FillRectangle(new SolidBrush(Item?.BackColor ?? SystemColors.Window), Bounds);
    public void DrawFocusRectangle() { }
    public void DrawText() => TextRenderer.DrawText(Graphics, Item?.Text, Item?.Font, Bounds, Item?.ForeColor ?? SystemColors.WindowText);
    public void DrawText(TextFormatFlags flags) => TextRenderer.DrawText(Graphics, Item?.Text, Item?.Font, Bounds, Item?.ForeColor ?? SystemColors.WindowText, flags);
}
public delegate void DrawListViewItemEventHandler(object? sender, DrawListViewItemEventArgs e);
public class DrawListViewSubItemEventArgs : EventArgs
{
    public DrawListViewSubItemEventArgs(Graphics graphics, Rectangle bounds, ListViewItem? item, ListViewItem.ListViewSubItem? subItem, int itemIndex, int columnIndex, ColumnHeader? header, ListViewItemStates itemState) { Graphics = graphics; Bounds = bounds; Item = item; SubItem = subItem; ItemIndex = itemIndex; ColumnIndex = columnIndex; Header = header; ItemState = itemState; }
    public Graphics Graphics { get; }
    public Rectangle Bounds { get; }
    public ListViewItem? Item { get; }
    public ListViewItem.ListViewSubItem? SubItem { get; }
    public int ItemIndex { get; }
    public int ColumnIndex { get; }
    public ColumnHeader? Header { get; }
    public ListViewItemStates ItemState { get; }
    public bool DrawDefault { get; set; }
    public void DrawBackground() { }
    public void DrawFocusRectangle(Rectangle bounds) { }
    public void DrawText() { }
    public void DrawText(TextFormatFlags flags) { }
}
public delegate void DrawListViewSubItemEventHandler(object? sender, DrawListViewSubItemEventArgs e);
public class DrawListViewColumnHeaderEventArgs : EventArgs
{
    public DrawListViewColumnHeaderEventArgs(Graphics graphics, Rectangle bounds, int columnIndex, ColumnHeader? header, ListViewItemStates state, Color foreColor, Color backColor, Font? font) { Graphics = graphics; Bounds = bounds; ColumnIndex = columnIndex; Header = header; State = state; ForeColor = foreColor; BackColor = backColor; Font = font; }
    public Graphics Graphics { get; }
    public Rectangle Bounds { get; }
    public int ColumnIndex { get; }
    public ColumnHeader? Header { get; }
    public ListViewItemStates State { get; }
    public Color ForeColor { get; }
    public Color BackColor { get; }
    public Font? Font { get; }
    public bool DrawDefault { get; set; }
    public void DrawBackground() { }
    public void DrawText() { }
    public void DrawText(TextFormatFlags flags) { }
}
public delegate void DrawListViewColumnHeaderEventHandler(object? sender, DrawListViewColumnHeaderEventArgs e);
public class ItemDragEventArgs : EventArgs
{
    public ItemDragEventArgs(MouseButtons button) { Button = button; }
    public ItemDragEventArgs(MouseButtons button, object? item) : this(button) { Item = item; }
    public MouseButtons Button { get; }
    public object? Item { get; }
}
public delegate void ItemDragEventHandler(object? sender, ItemDragEventArgs e);
public class ColumnClickEventArgs : EventArgs { public ColumnClickEventArgs(int column) { Column = column; } public int Column { get; } }
public delegate void ColumnClickEventHandler(object? sender, ColumnClickEventArgs e);
public class ItemCheckedEventArgs : EventArgs { public ItemCheckedEventArgs(ListViewItem item) { Item = item; } public ListViewItem Item { get; } }
public delegate void ItemCheckedEventHandler(object? sender, ItemCheckedEventArgs e);
public class ListViewItemMouseHoverEventArgs : EventArgs { public ListViewItemMouseHoverEventArgs(ListViewItem? item) { Item = item; } public ListViewItem? Item { get; } }
public delegate void ListViewItemMouseHoverEventHandler(object? sender, ListViewItemMouseHoverEventArgs e);
public class LabelEditEventArgs : EventArgs { public LabelEditEventArgs(int item) { Item = item; } public LabelEditEventArgs(int item, string? label) : this(item) { Label = label; } public int Item { get; } public string? Label { get; } public bool CancelEdit { get; set; } }
public delegate void LabelEditEventHandler(object? sender, LabelEditEventArgs e);
public class RetrieveVirtualItemEventArgs : EventArgs { public RetrieveVirtualItemEventArgs(int itemIndex) { ItemIndex = itemIndex; } public int ItemIndex { get; } public ListViewItem? Item { get; set; } }
public delegate void RetrieveVirtualItemEventHandler(object? sender, RetrieveVirtualItemEventArgs e);
public class ColumnWidthChangedEventArgs : EventArgs { public ColumnWidthChangedEventArgs(int columnIndex) { ColumnIndex = columnIndex; } public int ColumnIndex { get; } }
public delegate void ColumnWidthChangedEventHandler(object? sender, ColumnWidthChangedEventArgs e);
public class ColumnWidthChangingEventArgs : CancelEventArgs { public ColumnWidthChangingEventArgs(int columnIndex, int newWidth) { ColumnIndex = columnIndex; NewWidth = newWidth; } public int ColumnIndex { get; } public int NewWidth { get; set; } }
public delegate void ColumnWidthChangingEventHandler(object? sender, ColumnWidthChangingEventArgs e);
public class ListViewGroupEventArgs : EventArgs { public ListViewGroupEventArgs(int groupIndex) { GroupIndex = groupIndex; } public int GroupIndex { get; } }
public delegate void ListViewGroupEventHandler(object? sender, ListViewGroupEventArgs e);

// ----------------------------------------------------------------------------------------------------- TreeView
public class TreeNode : ICloneable
{
    public TreeNode() { Nodes = new TreeNodeCollection(this, null); }
    public TreeNode(string? text) : this() { Text = text ?? ""; }
    public TreeNode(string? text, TreeNode[] children) : this(text) { Nodes.AddRange(children); }
    public TreeNode(string? text, int imageIndex, int selectedImageIndex) : this(text) { ImageIndex = imageIndex; SelectedImageIndex = selectedImageIndex; }
    public string Text { get; set { field = value ?? ""; TreeView?.Invalidate(); } } = "";
    public string Name { get; set; } = "";
    public object? Tag { get; set; }
    public string ToolTipText { get; set; } = "";
    public int ImageIndex { get; set; } = -1;
    public string? ImageKey { get; set; }
    public int SelectedImageIndex { get; set; } = -1;
    public string? SelectedImageKey { get; set; }
    public int StateImageIndex { get; set; } = -1;
    public string? StateImageKey { get; set; }
    public bool Checked { get; set; }
    public Color ForeColor { get; set; }
    public Color BackColor { get; set; }
    public Font? NodeFont { get; set; }
    public ContextMenuStrip? ContextMenuStrip { get; set; }
    public TreeNodeCollection Nodes { get; }
    public TreeNode? Parent { get; internal set; }
    public TreeView? TreeView { get => field ?? Parent?.TreeView; internal set; }
    public bool IsExpanded { get; private set; }
    public bool IsSelected => TreeView?.SelectedNode == this;
    public bool IsVisible => true;
    public bool IsEditing => false;
    public int Index => Parent?.Nodes.IndexOf(this) ?? TreeView?.Nodes.IndexOf(this) ?? -1;
    public int Level => Parent is null ? 0 : Parent.Level + 1;
    public string FullPath => Parent is null ? Text : Parent.FullPath + (TreeView?.PathSeparator ?? "\\") + Text;
    public TreeNode? FirstNode => Nodes.Count > 0 ? Nodes[0] : null;
    public TreeNode? LastNode => Nodes.Count > 0 ? Nodes[Nodes.Count - 1] : null;
    public TreeNode? NextNode => Siblings is { } s && Index + 1 < s.Count ? s[Index + 1] : null;
    public TreeNode? PrevNode => Siblings is { } s && Index > 0 ? s[Index - 1] : null;
    public TreeNode? NextVisibleNode => null;
    public TreeNode? PrevVisibleNode => null;
    public Rectangle Bounds => Rectangle.Empty;
    private TreeNodeCollection? Siblings => Parent?.Nodes ?? TreeView?.Nodes;
    public void Expand() { if (IsExpanded) return; TreeViewCancelEventArgs e = new(this, false, TreeViewAction.Expand); TreeView?.RaiseBeforeExpand(e); if (e.Cancel) return; IsExpanded = true; TreeView?.RaiseAfterExpand(new TreeViewEventArgs(this, TreeViewAction.Expand)); TreeView?.Invalidate(); }
    public void ExpandAll() { Expand(); foreach (TreeNode n in Nodes) n.ExpandAll(); }
    public void Collapse() { if (!IsExpanded) return; TreeViewCancelEventArgs e = new(this, false, TreeViewAction.Collapse); TreeView?.RaiseBeforeCollapse(e); if (e.Cancel) return; IsExpanded = false; TreeView?.RaiseAfterCollapse(new TreeViewEventArgs(this, TreeViewAction.Collapse)); TreeView?.Invalidate(); }
    public void Collapse(bool ignoreChildren) => Collapse();
    public void Toggle() { if (IsExpanded) Collapse(); else Expand(); }
    public void EnsureVisible() { for (TreeNode? p = Parent; p is not null; p = p.Parent) p.Expand(); }
    public void Remove() => Siblings?.Remove(this);
    public void BeginEdit() { }
    public void EndEdit(bool cancel) { }
    public int GetNodeCount(bool includeSubTrees) => includeSubTrees ? Nodes.Cast<TreeNode>().Sum(n => 1 + n.GetNodeCount(true)) : Nodes.Count;
    public virtual object Clone() { TreeNode n = (TreeNode)MemberwiseClone(); return n; }
    public override string ToString() => "TreeNode: " + Text;
}

public class TreeNodeCollection : IList
{
    private readonly List<TreeNode> _nodes = [];
    private readonly TreeNode? _owner;
    private readonly TreeView? _tree;
    internal TreeNodeCollection(TreeNode? owner, TreeView? tree) { _owner = owner; _tree = tree; }
    public int Count => _nodes.Count;
    public bool IsReadOnly => false;
    public virtual TreeNode this[int index] { get => _nodes[index]; set { _nodes[index] = value; Attach(value); } }
    public virtual TreeNode? this[string key] => _nodes.FirstOrDefault(n => n.Name == key);
    private void Attach(TreeNode n) { n.Parent = _owner; if (_tree is not null) n.TreeView = _tree; Invalidate(); }
    private void Invalidate() => (_tree ?? _owner?.TreeView)?.Invalidate();
    public virtual int Add(TreeNode node) { _nodes.Add(node); Attach(node); return _nodes.Count - 1; }
    public virtual TreeNode Add(string? text) { TreeNode n = new(text); Add(n); return n; }
    public virtual TreeNode Add(string? key, string? text) { TreeNode n = new(text) { Name = key ?? "" }; Add(n); return n; }
    public virtual TreeNode Add(string? key, string? text, int imageIndex) { TreeNode n = new(text) { Name = key ?? "", ImageIndex = imageIndex }; Add(n); return n; }
    public virtual TreeNode Add(string? key, string? text, string? imageKey) { TreeNode n = new(text) { Name = key ?? "", ImageKey = imageKey }; Add(n); return n; }
    public virtual TreeNode Add(string? key, string? text, int imageIndex, int selectedImageIndex) { TreeNode n = new(text, imageIndex, selectedImageIndex) { Name = key ?? "" }; Add(n); return n; }
    public virtual void AddRange(TreeNode[] nodes) { foreach (TreeNode n in nodes) Add(n); }
    public virtual void Insert(int index, TreeNode node) { _nodes.Insert(index, node); Attach(node); }
    public virtual TreeNode Insert(int index, string? text) { TreeNode n = new(text); Insert(index, n); return n; }
    public virtual TreeNode Insert(int index, string? key, string? text) { TreeNode n = new(text) { Name = key ?? "" }; Insert(index, n); return n; }
    public void Remove(TreeNode node) { _nodes.Remove(node); node.Parent = null; Invalidate(); }
    public virtual void RemoveAt(int index) => Remove(_nodes[index]);
    public virtual void RemoveByKey(string key) { if (this[key] is { } n) Remove(n); }
    public virtual void Clear() { _nodes.Clear(); Invalidate(); }
    public bool Contains(TreeNode node) => _nodes.Contains(node);
    public virtual bool ContainsKey(string key) => this[key] is not null;
    public int IndexOf(TreeNode node) => _nodes.IndexOf(node);
    public virtual int IndexOfKey(string key) => this[key] is { } n ? IndexOf(n) : -1;
    public TreeNode[] Find(string key, bool searchAllChildren) => _nodes.Where(n => n.Name == key).Concat(searchAllChildren ? _nodes.SelectMany(n => n.Nodes.Find(key, true)) : []).ToArray();
    public void CopyTo(Array dest, int index) => ((ICollection)_nodes).CopyTo(dest, index);
    public IEnumerator GetEnumerator() => _nodes.ToArray().GetEnumerator();
    int IList.Add(object? node) => Add((TreeNode)node!);
    bool IList.Contains(object? node) => node is TreeNode n && Contains(n);
    int IList.IndexOf(object? node) => node is TreeNode n ? IndexOf(n) : -1;
    void IList.Insert(int index, object? node) => Insert(index, (TreeNode)node!);
    void IList.Remove(object? node) { if (node is TreeNode n) Remove(n); }
    bool IList.IsFixedSize => false;
    object? IList.this[int index] { get => this[index]; set => this[index] = (TreeNode)value!; }
    bool ICollection.IsSynchronized => false;
    object ICollection.SyncRoot => this;
}

public class TreeView : Control
{
    private TreeNode? _selected;
    public TreeView() { Nodes = new TreeNodeCollection(null, this); BackColor = SystemColors.Window; }
    protected override Size DefaultSize => new(121, 97);
    public TreeNodeCollection Nodes { get; }
    public TreeNode? SelectedNode
    {
        get => _selected;
        set
        {
            if (_selected == value) return;
            TreeViewCancelEventArgs ce = new(value, false, TreeViewAction.Unknown);
            OnBeforeSelect(ce);
            if (ce.Cancel) return;
            _selected = value;
            Invalidate();
            OnAfterSelect(new TreeViewEventArgs(value, TreeViewAction.Unknown));
        }
    }
    public TreeNode? TopNode { get; set; }
    public ImageList? ImageList { get; set; }
    public ImageList? StateImageList { get; set; }
    public int ImageIndex { get; set; } = -1;
    public string? ImageKey { get; set; }
    public int SelectedImageIndex { get; set; } = -1;
    public string? SelectedImageKey { get; set; }
    public int Indent { get; set; } = 19;
    public int ItemHeight { get; set; } = 20;
    public bool ShowLines { get; set; } = true;
    public bool ShowRootLines { get; set; } = true;
    public bool ShowPlusMinus { get; set; } = true;
    public bool ShowNodeToolTips { get; set; }
    public bool FullRowSelect { get; set; }
    public bool HideSelection { get; set; } = true;
    public bool HotTracking { get; set; }
    public bool CheckBoxes { get; set; }
    public bool LabelEdit { get; set; }
    public bool Scrollable { get; set; } = true;
    public bool Sorted { get; set; }
    public IComparer? TreeViewNodeSorter { get; set; }
    public string PathSeparator { get; set; } = "\\";
    public TreeViewDrawMode DrawMode { get; set; }
    public BorderStyle BorderStyle { get; set; } = BorderStyle.Fixed3D;
    public Color LineColor { get; set; } = Color.Gray;
    public int VisibleCount => Math.Max(1, Height / ItemHeight);
    public void BeginUpdate() { }
    public void EndUpdate() => Invalidate();
    public void ExpandAll() { foreach (TreeNode n in Nodes) n.ExpandAll(); }
    public void CollapseAll() { foreach (TreeNode n in Nodes) n.Collapse(); }
    public void Sort() { }
    public TreeNode? GetNodeAt(Point pt) => GetNodeAt(pt.X, pt.Y);
    public TreeNode? GetNodeAt(int x, int y) { List<TreeNode> v = VisibleNodes(); int i = y / ItemHeight; return i >= 0 && i < v.Count ? v[i] : null; }
    public TreeViewHitTestInfo HitTest(Point pt) => new(GetNodeAt(pt), TreeViewHitTestLocations.Label);
    public TreeViewHitTestInfo HitTest(int x, int y) => HitTest(new Point(x, y));
    public int GetNodeCount(bool includeSubTrees) => Nodes.Cast<TreeNode>().Sum(n => 1 + (includeSubTrees ? n.GetNodeCount(true) : 0));

    private List<TreeNode> VisibleNodes()
    {
        List<TreeNode> list = [];
        void Walk(TreeNodeCollection c) { foreach (TreeNode n in c) { list.Add(n); if (n.IsExpanded) Walk(n.Nodes); } }
        Walk(Nodes);
        return list;
    }

    internal void RaiseBeforeExpand(TreeViewCancelEventArgs e) => OnBeforeExpand(e);
    internal void RaiseAfterExpand(TreeViewEventArgs e) => OnAfterExpand(e);
    internal void RaiseBeforeCollapse(TreeViewCancelEventArgs e) => OnBeforeCollapse(e);
    internal void RaiseAfterCollapse(TreeViewEventArgs e) => OnAfterCollapse(e);

    protected override void OnMouseDown(MouseEventArgs e)
    {
        Focus();
        if (GetNodeAt(e.Location) is { } n)
        {
            int glyphX = n.Level * Indent;
            if (n.Nodes.Count > 0 && e.X >= glyphX && e.X < glyphX + Indent) n.Toggle();
            else SelectedNode = n;
            NodeMouseClick?.Invoke(this, new TreeNodeMouseClickEventArgs(n, e.Button, e.Clicks, e.X, e.Y));
        }
        base.OnMouseDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.FillRectangle(new SolidBrush(BackColor), ClientRectangle);
        int y = 0;
        foreach (TreeNode n in VisibleNodes())
        {
            int x = n.Level * Indent;
            Rectangle row = new(0, y, Width, ItemHeight);
            if (DrawMode != TreeViewDrawMode.Normal && DrawNode is not null)
            {
                DrawTreeNodeEventArgs de = new(g, n, new Rectangle(x + Indent, y, Width - x - Indent, ItemHeight), n == _selected ? TreeNodeStates.Selected : 0);
                DrawNode(this, de);
                if (!de.DrawDefault) { y += ItemHeight; continue; }
            }
            if (n.Nodes.Count > 0 && ShowPlusMinus)
            {
                Pen p = new(Color.FromArgb(0x60, 0x60, 0x60));
                int cx = x + Indent / 2, cy = y + ItemHeight / 2;
                if (n.IsExpanded) g.DrawLines(p, [new Point(cx - 4, cy - 2), new Point(cx, cy + 2), new Point(cx + 4, cy - 2)]);
                else g.DrawLines(p, [new Point(cx - 2, cy - 4), new Point(cx + 2, cy), new Point(cx - 2, cy + 4)]);
            }
            int tx = x + Indent;
            if (ImageList is { } il)
            {
                int ii = n == _selected && n.SelectedImageIndex >= 0 ? n.SelectedImageIndex : n.ImageIndex;
                Image? img = ii >= 0 && ii < il.Images.Count ? il.Images[ii] : n.ImageKey is { } k ? il.Images[k] : null;
                if (img is not null) g.DrawImage(img, tx, y + (ItemHeight - 16) / 2, 16, 16);
                tx += 20;
            }
            Size ts = TextRenderer.MeasureText(n.Text, n.NodeFont ?? Font);
            if (n == _selected) g.FillRectangle(new SolidBrush(Focused ? SystemColors.Highlight : Color.FromArgb(0xD9, 0xD9, 0xD9)), FullRowSelect ? row : new Rectangle(tx - 2, y, ts.Width + 4, ItemHeight));
            TextRenderer.DrawText(g, n.Text, n.NodeFont ?? Font, new Rectangle(tx, y, Width - tx, ItemHeight), n == _selected && Focused ? SystemColors.HighlightText : (n.ForeColor.IsEmpty ? ForeColor : n.ForeColor), TextFormatFlags.VerticalCenter);
            y += ItemHeight;
            if (y > Height) break;
        }
        if (BorderStyle != BorderStyle.None) g.DrawRectangle(new Pen(Color.FromArgb(0xAD, 0xAD, 0xAD)), new Rectangle(0, 0, Width - 1, Height - 1));
        base.OnPaint(e);
    }

    protected virtual void OnAfterSelect(TreeViewEventArgs e) => AfterSelect?.Invoke(this, e);
    protected virtual void OnBeforeExpand(TreeViewCancelEventArgs e) => BeforeExpand?.Invoke(this, e);
    protected virtual void OnAfterExpand(TreeViewEventArgs e) => AfterExpand?.Invoke(this, e);
    protected virtual void OnBeforeCollapse(TreeViewCancelEventArgs e) => BeforeCollapse?.Invoke(this, e);
    protected virtual void OnAfterCollapse(TreeViewEventArgs e) => AfterCollapse?.Invoke(this, e);
    protected virtual void OnNodeMouseClick(TreeNodeMouseClickEventArgs e) => NodeMouseClick?.Invoke(this, e);
    protected virtual void OnNodeMouseDoubleClick(TreeNodeMouseClickEventArgs e) => NodeMouseDoubleClick?.Invoke(this, e);
    protected virtual void OnDrawNode(DrawTreeNodeEventArgs e) => DrawNode?.Invoke(this, e);
    protected virtual void OnItemDrag(ItemDragEventArgs e) => ItemDrag?.Invoke(this, e);
    public event TreeViewEventHandler? AfterSelect;
    public event TreeViewCancelEventHandler? BeforeSelect;
    protected virtual void OnBeforeSelect(TreeViewCancelEventArgs e) => BeforeSelect?.Invoke(this, e);
    public event TreeViewCancelEventHandler? BeforeExpand;
    public event TreeViewEventHandler? AfterExpand;
    public event TreeViewCancelEventHandler? BeforeCollapse;
    public event TreeViewEventHandler? AfterCollapse;
    public event TreeViewCancelEventHandler? BeforeCheck;
    public event TreeViewEventHandler? AfterCheck;
    public event TreeNodeMouseClickEventHandler? NodeMouseClick;
    public event TreeNodeMouseClickEventHandler? NodeMouseDoubleClick;
    public event TreeNodeMouseHoverEventHandler? NodeMouseHover;
    public event DrawTreeNodeEventHandler? DrawNode;
    public event ItemDragEventHandler? ItemDrag;
    public event NodeLabelEditEventHandler? BeforeLabelEdit;
    public event NodeLabelEditEventHandler? AfterLabelEdit;
}

public class TreeViewEventArgs : EventArgs
{
    public TreeViewEventArgs(TreeNode? node) { Node = node; }
    public TreeViewEventArgs(TreeNode? node, TreeViewAction action) : this(node) { Action = action; }
    public TreeNode? Node { get; }
    public TreeViewAction Action { get; }
}
public delegate void TreeViewEventHandler(object? sender, TreeViewEventArgs e);
public class TreeViewCancelEventArgs : CancelEventArgs
{
    public TreeViewCancelEventArgs(TreeNode? node, bool cancel, TreeViewAction action) : base(cancel) { Node = node; Action = action; }
    public TreeNode? Node { get; }
    public TreeViewAction Action { get; }
}
public delegate void TreeViewCancelEventHandler(object? sender, TreeViewCancelEventArgs e);
public class TreeNodeMouseClickEventArgs : MouseEventArgs
{
    public TreeNodeMouseClickEventArgs(TreeNode node, MouseButtons button, int clicks, int x, int y) : base(button, clicks, x, y, 0) { Node = node; }
    public TreeNode Node { get; }
}
public delegate void TreeNodeMouseClickEventHandler(object? sender, TreeNodeMouseClickEventArgs e);
public class TreeNodeMouseHoverEventArgs : EventArgs { public TreeNodeMouseHoverEventArgs(TreeNode node) { Node = node; } public TreeNode Node { get; } }
public delegate void TreeNodeMouseHoverEventHandler(object? sender, TreeNodeMouseHoverEventArgs e);
public class DrawTreeNodeEventArgs : EventArgs
{
    public DrawTreeNodeEventArgs(Graphics graphics, TreeNode? node, Rectangle bounds, TreeNodeStates state) { Graphics = graphics; Node = node; Bounds = bounds; State = state; }
    public Graphics Graphics { get; }
    public TreeNode? Node { get; }
    public Rectangle Bounds { get; }
    public TreeNodeStates State { get; }
    public bool DrawDefault { get; set; }
}
public delegate void DrawTreeNodeEventHandler(object? sender, DrawTreeNodeEventArgs e);
public class NodeLabelEditEventArgs : EventArgs { public NodeLabelEditEventArgs(TreeNode? node) { Node = node; } public NodeLabelEditEventArgs(TreeNode? node, string? label) : this(node) { Label = label; } public TreeNode? Node { get; } public string? Label { get; } public bool CancelEdit { get; set; } }
public delegate void NodeLabelEditEventHandler(object? sender, NodeLabelEditEventArgs e);
public class TreeViewHitTestInfo
{
    public TreeViewHitTestInfo(TreeNode? hitNode, TreeViewHitTestLocations hitLocation) { Node = hitNode; Location = hitLocation; }
    public TreeNode? Node { get; }
    public TreeViewHitTestLocations Location { get; }
}

public class PropertyGrid : ContainerControl
{
    public object? SelectedObject { get; set; }
    public object[]? SelectedObjects { get; set; }
    public bool ToolbarVisible { get; set; } = true;
    public bool HelpVisible { get; set; } = true;
    public PropertySort PropertySort { get; set; }
    public GridItem? SelectedGridItem { get; set; }
    public void Refresh2() { }
    public void ExpandAllGridItems() { }
    public void CollapseAllGridItems() { }
    public event PropertyValueChangedEventHandler? PropertyValueChanged;
    public event SelectedGridItemChangedEventHandler? SelectedGridItemChanged;
}
public abstract class GridItem { public abstract string? Label { get; } public abstract object? Value { get; } public abstract GridItem? Parent { get; } public abstract GridItemCollection GridItems { get; } public abstract GridItemType GridItemType { get; } public abstract PropertyDescriptor? PropertyDescriptor { get; } public virtual bool Expanded { get; set; } }
public class GridItemCollection : List<GridItem> { }
public class PropertyValueChangedEventArgs : EventArgs { public PropertyValueChangedEventArgs(GridItem? changedItem, object? oldValue) { ChangedItem = changedItem; OldValue = oldValue; } public GridItem? ChangedItem { get; } public object? OldValue { get; } }
public delegate void PropertyValueChangedEventHandler(object? s, PropertyValueChangedEventArgs e);
public class SelectedGridItemChangedEventArgs : EventArgs { public SelectedGridItemChangedEventArgs(GridItem? oldSel, GridItem? newSel) { OldSelection = oldSel; NewSelection = newSel; } public GridItem? OldSelection { get; } public GridItem? NewSelection { get; } }
public delegate void SelectedGridItemChangedEventHandler(object? sender, SelectedGridItemChangedEventArgs e);
