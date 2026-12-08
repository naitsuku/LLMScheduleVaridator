using System.ComponentModel;
using Avalonia.Layout;
using AC = Avalonia.Controls;
using AM = Avalonia.Media;

namespace System.Windows.Forms;

public class ListBox : ListControl
{
    private int _selectedIndex = -1;
    private bool _syncing;
    protected override Size DefaultSize => new(120, 96);
    public ListBox()
    {
        Items = new ObjectCollection(this);
        Items.Changed += SyncItems;
        SelectedIndices = new SelectedIndexCollection(this);
        SelectedItems = new SelectedObjectCollection(this);
    }
    public ObjectCollection Items { get; }
    public SelectedIndexCollection SelectedIndices { get; }
    public SelectedObjectCollection SelectedItems { get; }
    public SelectionMode SelectionMode { get; set; } = SelectionMode.One;
    public bool Sorted { get; set; }
    public bool IntegralHeight { get; set; } = true;
    public int ItemHeight { get; set; } = 15;
    public int PreferredHeight => Items.Count * ItemHeight + 4;
    public bool HorizontalScrollbar { get; set; }
    public bool ScrollAlwaysVisible { get; set; }
    public bool MultiColumn { get; set; }
    public int ColumnWidth { get; set; }
    public int TopIndex { get; set; }
    public bool UseTabStops { get; set; } = true;
    public virtual DrawMode DrawMode { get; set; }
    public BorderStyle BorderStyle { get; set; } = BorderStyle.Fixed3D;
    public void BeginUpdate() { }
    public void EndUpdate() { }
    public void ClearSelected() => SelectedIndex = -1;
    public bool GetSelected(int index) => index == _selectedIndex;
    public void SetSelected(int index, bool value) { if (value) SelectedIndex = index; else if (index == _selectedIndex) SelectedIndex = -1; }
    public int IndexFromPoint(Point p) => -1;
    public int IndexFromPoint(int x, int y) => -1;
    public Rectangle GetItemRectangle(int index) => new(0, index * ItemHeight, Width, ItemHeight);
    public int GetItemHeight(int index) => ItemHeight;
    public int FindString(string? s) => Items.Items.ToList().FindIndex(i => GetItemText(i).StartsWith(s ?? "", StringComparison.OrdinalIgnoreCase));
    public int FindStringExact(string? s) => Items.Items.ToList().FindIndex(i => GetItemText(i) == s);
    public override int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            if (_selectedIndex == value) return;
            _selectedIndex = value;
            if (ContentNative is AC.ListBox lb && !_syncing) { _syncing = true; lb.SelectedIndex = value; _syncing = false; }
            OnSelectedIndexChanged(EventArgs.Empty);
            OnSelectedValueChanged(EventArgs.Empty);
        }
    }
    public object? SelectedItem { get => _selectedIndex >= 0 && _selectedIndex < Items.Count ? Items[_selectedIndex] : null; set => SelectedIndex = value is null ? -1 : Items.IndexOf(value); }

    internal override AC.Control? CreateContentNative()
    {
        AC.ListBox lb = new() { BorderThickness = new Avalonia.Thickness(BorderStyle == BorderStyle.None ? 0 : 1), BorderBrush = AM.Brushes.Gray };
        lb.SelectionChanged += (_, _) => { if (_syncing) return; _syncing = true; SelectedIndex = lb.SelectedIndex; _syncing = false; };
        return lb;
    }
    internal override void OnNativeCreated() => SyncItems();
    private void SyncItems()
    {
        if (ContentNative is not AC.ListBox lb) return;
        _syncing = true;
        lb.ItemsSource = Items.Items.Select(i => new AC.TextBlock { Text = GetItemText(i), Padding = new Avalonia.Thickness(2, 0) }).ToList();
        lb.SelectedIndex = _selectedIndex;
        _syncing = false;
    }
    protected virtual void OnSelectedIndexChanged(EventArgs e) => SelectedIndexChanged?.Invoke(this, e);
    protected virtual void OnDrawItem(DrawItemEventArgs e) => DrawItem?.Invoke(this, e);
    protected virtual void OnMeasureItem(MeasureItemEventArgs e) => MeasureItem?.Invoke(this, e);
    public event EventHandler? SelectedIndexChanged;
    public event DrawItemEventHandler? DrawItem;
    public event MeasureItemEventHandler? MeasureItem;

    public class ObjectCollection : ObjectItemCollection { public ObjectCollection(ListBox owner) { } }
    public class SelectedIndexCollection : IEnumerable
    {
        private readonly ListBox _owner;
        public SelectedIndexCollection(ListBox owner) { _owner = owner; }
        public int Count => _owner._selectedIndex >= 0 ? 1 : 0;
        public int this[int index] => _owner._selectedIndex;
        public bool Contains(int selectedIndex) => selectedIndex == _owner._selectedIndex;
        public void Add(int index) => _owner.SelectedIndex = index;
        public void Clear() => _owner.SelectedIndex = -1;
        public IEnumerator GetEnumerator() => (Count == 0 ? Array.Empty<int>() : [_owner._selectedIndex]).GetEnumerator();
    }
    public class SelectedObjectCollection : IEnumerable
    {
        private readonly ListBox _owner;
        public SelectedObjectCollection(ListBox owner) { _owner = owner; }
        public int Count => _owner.SelectedItem is null ? 0 : 1;
        public object? this[int index] => _owner.SelectedItem;
        public bool Contains(object? selectedObject) => Equals(_owner.SelectedItem, selectedObject);
        public IEnumerator GetEnumerator() => (_owner.SelectedItem is { } s ? new[] { s } : []).GetEnumerator();
        public void Add(object value) => _owner.SelectedItem = value;
        public void Clear() => _owner.SelectedIndex = -1;
        public void CopyTo(Array destination, int index) { if (_owner.SelectedItem is { } s) destination.SetValue(s, index); }
    }
}

public class CheckedListBox : ListBox
{
    private readonly HashSet<int> _checked = [];
    public CheckedListBox() { CheckedItems = new CheckedItemCollection(this); CheckedIndices = new CheckedIndexCollection(this); }
    public bool CheckOnClick { get; set; }
    public bool ThreeDCheckBoxes { get; set; }
    public CheckedItemCollection CheckedItems { get; }
    public CheckedIndexCollection CheckedIndices { get; }
    public bool GetItemChecked(int index) => _checked.Contains(index);
    public CheckState GetItemCheckState(int index) => _checked.Contains(index) ? CheckState.Checked : CheckState.Unchecked;
    public void SetItemChecked(int index, bool value) => SetItemCheckState(index, value ? CheckState.Checked : CheckState.Unchecked);
    public void SetItemCheckState(int index, CheckState value)
    {
        ItemCheckEventArgs e = new(index, value, GetItemCheckState(index));
        ItemCheck?.Invoke(this, e);
        if (e.NewValue == CheckState.Unchecked) _checked.Remove(index); else _checked.Add(index);
    }
    public event ItemCheckEventHandler? ItemCheck;
    public class CheckedItemCollection : IEnumerable
    {
        private readonly CheckedListBox _o;
        public CheckedItemCollection(CheckedListBox o) { _o = o; }
        public int Count => _o._checked.Count;
        public object this[int index] => _o.Items[_o._checked.Order().ElementAt(index)];
        public bool Contains(object item) => _o._checked.Contains(_o.Items.IndexOf(item));
        public IEnumerator GetEnumerator() => _o._checked.Order().Select(i => _o.Items[i]).GetEnumerator();
    }
    public class CheckedIndexCollection : IEnumerable
    {
        private readonly CheckedListBox _o;
        public CheckedIndexCollection(CheckedListBox o) { _o = o; }
        public int Count => _o._checked.Count;
        public int this[int index] => _o._checked.Order().ElementAt(index);
        public bool Contains(int index) => _o._checked.Contains(index);
        public IEnumerator GetEnumerator() => _o._checked.Order().GetEnumerator();
    }
}

/// <summary>Split container with two panels and a draggable splitter (drawn by the shim).</summary>
public class SplitContainer : ContainerControl, ISupportInitialize
{
    private int _splitterDistance = 50;
    private Orientation _orientation = Orientation.Vertical;
    private bool _dragging;
    public SplitContainer()
    {
        Panel1 = new SplitterPanel(this);
        Panel2 = new SplitterPanel(this);
        Controls.Add(Panel1);
        Controls.Add(Panel2);
    }
    protected override Size DefaultSize => new(150, 100);
    public SplitterPanel Panel1 { get; }
    public SplitterPanel Panel2 { get; }
    public Orientation Orientation { get => _orientation; set { _orientation = value; PerformLayout(); } }
    public int SplitterDistance { get => _splitterDistance; set { _splitterDistance = value; PerformLayout(); SplitterMoved?.Invoke(this, new SplitterEventArgs(0, 0, value, 0)); } }
    public int SplitterWidth { get; set; } = 4;
    public int SplitterIncrement { get; set; } = 1;
    public Rectangle SplitterRectangle => _orientation == Orientation.Vertical ? new Rectangle(_splitterDistance, 0, SplitterWidth, Height) : new Rectangle(0, _splitterDistance, Width, SplitterWidth);
    public FixedPanel FixedPanel { get; set; }
    public bool IsSplitterFixed { get; set; }
    public bool Panel1Collapsed { get; set { field = value; PerformLayout(); } }
    public bool Panel2Collapsed { get; set { field = value; PerformLayout(); } }
    public int Panel1MinSize { get; set; } = 25;
    public int Panel2MinSize { get; set; } = 25;
    public BorderStyle BorderStyle { get; set; }
    public void BeginInit() { }
    public void EndInit() { }
    public event SplitterEventHandler? SplitterMoved;
    public event SplitterCancelEventHandler? SplitterMoving;
    public override Layout.LayoutEngine LayoutEngine => SplitLayout.Instance;

    internal void LayoutPanels()
    {
        Rectangle r = ClientRectangle;
        bool v = _orientation == Orientation.Vertical;
        if (Panel1Collapsed) { Panel1.Visible = false; Panel2.Visible = true; Panel2.SetBoundsByLayout(r); return; }
        if (Panel2Collapsed) { Panel2.Visible = false; Panel1.Visible = true; Panel1.SetBoundsByLayout(r); return; }
        Panel1.Visible = Panel2.Visible = true;
        int total = v ? r.Width : r.Height;
        int d = Math.Clamp(_splitterDistance, Math.Min(Panel1MinSize, total), Math.Max(0, total - SplitterWidth - Panel2MinSize));
        if (v) { Panel1.SetBoundsByLayout(new Rectangle(0, 0, d, r.Height)); Panel2.SetBoundsByLayout(new Rectangle(d + SplitterWidth, 0, Math.Max(0, r.Width - d - SplitterWidth), r.Height)); }
        else { Panel1.SetBoundsByLayout(new Rectangle(0, 0, r.Width, d)); Panel2.SetBoundsByLayout(new Rectangle(0, d + SplitterWidth, r.Width, Math.Max(0, r.Height - d - SplitterWidth))); }
    }

    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (!IsSplitterFixed && SplitterRectangle.Contains(e.Location)) _dragging = true; }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Cursor = SplitterRectangle.Contains(e.Location) || _dragging ? (_orientation == Orientation.Vertical ? Cursors.VSplit : Cursors.HSplit) : Cursors.Default;
        if (_dragging) SplitterDistance = _orientation == Orientation.Vertical ? e.X : e.Y;
    }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _dragging = false; }

    private sealed class SplitLayout : Layout.LayoutEngine
    {
        public static readonly SplitLayout Instance = new();
        public override bool Layout(object container, LayoutEventArgs args) { ((SplitContainer)container).LayoutPanels(); return false; }
    }
}

public sealed class SplitterPanel : Panel
{
    public SplitterPanel(SplitContainer owner) { Owner = owner; }
    internal SplitContainer Owner { get; }
    public new DockStyle Dock { get => base.Dock; set { } }
}

public class SplitterEventArgs : EventArgs
{
    public SplitterEventArgs(int x, int y, int splitX, int splitY) { X = x; Y = y; SplitX = splitX; SplitY = splitY; }
    public int X { get; }
    public int Y { get; }
    public int SplitX { get; set; }
    public int SplitY { get; set; }
}
public delegate void SplitterEventHandler(object? sender, SplitterEventArgs e);
public class SplitterCancelEventArgs : CancelEventArgs
{
    public SplitterCancelEventArgs(int mouseCursorX, int mouseCursorY, int splitX, int splitY) { SplitX = splitX; SplitY = splitY; }
    public int SplitX { get; set; }
    public int SplitY { get; set; }
}
public delegate void SplitterCancelEventHandler(object? sender, SplitterCancelEventArgs e);

public class Splitter : Control
{
    public int SplitPosition { get; set; }
    public int MinSize { get; set; } = 25;
    public int MinExtra { get; set; } = 25;
    public BorderStyle BorderStyle { get; set; }
    public event SplitterEventHandler? SplitterMoved;
}

/// <summary>Tab control: a header strip of tab buttons over a content area holding the selected TabPage.</summary>
public class TabControl : Control
{
    private int _selectedIndex = -1;
    private AC.StackPanel? _strip;
    public TabControl() { TabPages = new TabPageCollection(this); }
    protected override Size DefaultSize => new(200, 100);
    public TabPageCollection TabPages { get; }
    public int TabCount => TabPages.Count;
    public TabAlignment Alignment { get; set; }
    public TabAppearance Appearance { get; set; }
    public TabDrawMode DrawMode { get; set; }
    public TabSizeMode SizeMode { get; set; }
    public Size ItemSize { get; set; } = new(0, 22);
    public Point Padding2 { get; set; }
    public bool Multiline { get; set; }
    public bool HotTrack { get; set; }
    public bool ShowToolTips { get; set; }
    public ImageList? ImageList { get; set; }
    public int RowCount => 1;
    public new Point Padding { get; set; } = new(6, 3);
    public TabPage? SelectedTab { get => _selectedIndex >= 0 && _selectedIndex < TabPages.Count ? TabPages[_selectedIndex] : null; set => SelectedIndex = value is null ? -1 : TabPages.IndexOf(value); }
    public int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            if (_selectedIndex == value) return;
            TabControlCancelEventArgs ce = new(SelectedTab, _selectedIndex, false, TabControlAction.Deselecting);
            Deselecting?.Invoke(this, ce);
            if (ce.Cancel) return;
            _selectedIndex = value;
            UpdatePages();
            Selected?.Invoke(this, new TabControlEventArgs(SelectedTab, value, TabControlAction.Selected));
            OnSelectedIndexChanged(EventArgs.Empty);
        }
    }
    public Rectangle GetTabRect(int index) => new(index * 80, 0, 80, ItemSize.Height);
    public void SelectTab(int index) => SelectedIndex = index;
    public void SelectTab(TabPage tabPage) => SelectedTab = tabPage;
    public void SelectTab(string tabPageName) => SelectedTab = TabPages.Cast<TabPage>().FirstOrDefault(t => t.Name == tabPageName);
    public void DeselectTab(int index) { }
    public override Rectangle DisplayRectangle => new(4, ItemSize.Height + 4, Math.Max(0, Width - 8), Math.Max(0, Height - ItemSize.Height - 8));
    public override Layout.LayoutEngine LayoutEngine => TabLayout.Instance;
    protected virtual void OnSelectedIndexChanged(EventArgs e) => SelectedIndexChanged?.Invoke(this, e);
    protected virtual void OnDrawItem(DrawItemEventArgs e) => DrawItem?.Invoke(this, e);
    public event EventHandler? SelectedIndexChanged;
    public event TabControlCancelEventHandler? Selecting;
    public event TabControlCancelEventHandler? Deselecting;
    public event TabControlEventHandler? Selected;
    public event TabControlEventHandler? Deselected;
    public event DrawItemEventHandler? DrawItem;

    internal override AC.Control? CreateContentNative()
    {
        _strip = new AC.StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top, Height = ItemSize.Height, Spacing = 1 };
        AC.Border border = new() { BorderBrush = new AM.SolidColorBrush(Color.FromArgb(0xAD, 0xAD, 0xAD).ToAvalonia()), BorderThickness = new Avalonia.Thickness(1), Margin = new Avalonia.Thickness(0, ItemSize.Height, 0, 0), Background = AM.Brushes.White };
        AC.Panel p = new();
        p.Children.Add(border);
        p.Children.Add(_strip);
        RebuildStrip();
        return p;
    }

    internal void PagesChanged()
    {
        if (_selectedIndex < 0 && TabPages.Count > 0) _selectedIndex = 0;
        if (_selectedIndex >= TabPages.Count) _selectedIndex = TabPages.Count - 1;
        RebuildStrip();
        UpdatePages();
    }

    private void RebuildStrip()
    {
        if (_strip is null) return;
        _strip.Children.Clear();
        for (int i = 0; i < TabPages.Count; i++)
        {
            int idx = i;
            TabPage page = TabPages[i];
            AC.Button b = new()
            {
                Content = TextMetrics.StripMnemonic(page.Text),
                Padding = new Avalonia.Thickness(8, 2),
                MinHeight = 0,
                FontSize = Font.PixelSize,
                Background = new AM.SolidColorBrush(idx == _selectedIndex ? AM.Colors.White : AM.Color.FromRgb(0xF0, 0xF0, 0xF0)),
                BorderThickness = new Avalonia.Thickness(1, 1, 1, idx == _selectedIndex ? 0 : 1),
                CornerRadius = new Avalonia.CornerRadius(0),
            };
            b.Click += (_, _) => SelectedIndex = idx;
            _strip.Children.Add(b);
        }
    }

    private void UpdatePages()
    {
        for (int i = 0; i < TabPages.Count; i++) TabPages[i].Visible = i == _selectedIndex;
        RebuildStrip();
        PerformLayout();
    }

    public class TabPageCollection : IList
    {
        private readonly TabControl _owner;
        public TabPageCollection(TabControl owner) { _owner = owner; }
        public int Count => _owner.Controls.Count;
        public TabPage this[int index] => (TabPage)_owner.Controls[index];
        public TabPage? this[string key] => _owner.Controls.Cast<Control>().OfType<TabPage>().FirstOrDefault(t => t.Name == key);
        public void Add(TabPage value) { _owner.Controls.Add(value); _owner.PagesChanged(); }
        public void Add(string? text) => Add(new TabPage(text));
        public void Add(string? key, string? text) => Add(new TabPage(text) { Name = key ?? "" });
        public void AddRange(TabPage[] pages) { foreach (TabPage p in pages) Add(p); }
        public void Insert(int index, TabPage tabPage) { _owner.Controls.Add(tabPage); _owner.Controls.SetChildIndex(tabPage, index); _owner.PagesChanged(); }
        public void Remove(TabPage value) { _owner.Controls.Remove(value); _owner.PagesChanged(); }
        public void RemoveAt(int index) => Remove(this[index]);
        public void RemoveByKey(string key) { if (this[key] is { } p) Remove(p); }
        public void Clear() { _owner.Controls.Clear(); _owner.PagesChanged(); }
        public bool Contains(TabPage page) => _owner.Controls.Contains(page);
        public bool ContainsKey(string key) => this[key] is not null;
        public int IndexOf(TabPage page) => _owner.Controls.IndexOf(page);
        public int IndexOfKey(string key) => this[key] is { } p ? IndexOf(p) : -1;
        public IEnumerator GetEnumerator() => _owner.Controls.GetEnumerator();
        int IList.Add(object? value) { Add((TabPage)value!); return Count - 1; }
        bool IList.Contains(object? value) => value is TabPage p && Contains(p);
        int IList.IndexOf(object? value) => value is TabPage p ? IndexOf(p) : -1;
        void IList.Insert(int index, object? value) => Insert(index, (TabPage)value!);
        void IList.Remove(object? value) { if (value is TabPage p) Remove(p); }
        bool IList.IsFixedSize => false;
        bool IList.IsReadOnly => false;
        object? IList.this[int index] { get => this[index]; set => throw new NotSupportedException(); }
        void ICollection.CopyTo(Array array, int index) { }
        bool ICollection.IsSynchronized => false;
        object ICollection.SyncRoot => this;
    }

    private sealed class TabLayout : Layout.LayoutEngine
    {
        public static readonly TabLayout Instance = new();
        public override bool Layout(object container, LayoutEventArgs args)
        {
            TabControl t = (TabControl)container;
            foreach (Control c in t.Controls) c.SetBoundsByLayout(t.DisplayRectangle);
            return false;
        }
    }
}

public class TabPage : Panel
{
    public TabPage() { }
    public TabPage(string? text) { Text = text; }
    public int ImageIndex { get; set; } = -1;
    public string ImageKey { get; set; } = "";
    public string ToolTipText { get; set; } = "";
    public bool UseVisualStyleBackColor { get; set; }
    public override string Text { get => base.Text; set { base.Text = value; (Parent as TabControl)?.PagesChanged(); } }
    public static TabPage? GetTabPageOfComponent(object? comp) => (comp as Control)?.Parent as TabPage;
}

public class TabControlEventArgs : EventArgs
{
    public TabControlEventArgs(TabPage? tabPage, int tabPageIndex, TabControlAction action) { TabPage = tabPage; TabPageIndex = tabPageIndex; Action = action; }
    public TabPage? TabPage { get; }
    public int TabPageIndex { get; }
    public TabControlAction Action { get; }
}
public delegate void TabControlEventHandler(object? sender, TabControlEventArgs e);
public class TabControlCancelEventArgs : CancelEventArgs
{
    public TabControlCancelEventArgs(TabPage? tabPage, int tabPageIndex, bool cancel, TabControlAction action) : base(cancel) { TabPage = tabPage; TabPageIndex = tabPageIndex; Action = action; }
    public TabPage? TabPage { get; }
    public int TabPageIndex { get; }
    public TabControlAction Action { get; }
}
public delegate void TabControlCancelEventHandler(object? sender, TabControlCancelEventArgs e);

public class ErrorProvider : Component, IExtenderProvider, ISupportInitialize
{
    public void BeginInit() { }
    public void EndInit() { }
    private readonly Dictionary<Control, string> _errors = [];
    public ErrorProvider() { }
    public ErrorProvider(IContainer container) : this() { container.Add(this); }
    public ErrorProvider(ContainerControl parentControl) : this() { ContainerControl = parentControl; }
    public ContainerControl? ContainerControl { get; set; }
    public ErrorBlinkStyle BlinkStyle { get; set; }
    public int BlinkRate { get; set; } = 250;
    public Icon? Icon { get; set; }
    public bool HasErrors => _errors.Count > 0;
    public bool CanExtend(object extendee) => extendee is Control;
    public string GetError(Control control) => _errors.TryGetValue(control, out string? e) ? e : "";
    public void SetError(Control control, string? value) { if (string.IsNullOrEmpty(value)) _errors.Remove(control); else _errors[control] = value; }
    public void SetIconAlignment(Control control, ErrorIconAlignment value) { }
    public void SetIconPadding(Control control, int padding) { }
    public void Clear() => _errors.Clear();
}

public static class Clipboard
{
    // Clipboard access is asynchronous in Avalonia; the shim keeps a process-local copy as fallback.
    private static IDataObject? s_data;
    public static void SetText(string text) { s_data = new DataObject(DataFormats.UnicodeText, text); _ = SetNativeText(text); }
    public static void SetText(string text, TextDataFormat format) => SetText(text);
    public static string GetText() => s_data?.GetData(DataFormats.UnicodeText) as string ?? "";
    public static string GetText(TextDataFormat format) => GetText();
    public static bool ContainsText() => s_data?.GetDataPresent(DataFormats.UnicodeText) ?? false;
    public static bool ContainsText(TextDataFormat format) => ContainsText();
    public static void SetDataObject(object data) { s_data = data as IDataObject ?? new DataObject(data); if (data is string s) _ = SetNativeText(s); }
    public static void SetDataObject(object data, bool copy) => SetDataObject(data);
    public static void SetDataObject(object data, bool copy, int retryTimes, int retryDelay) => SetDataObject(data);
    public static IDataObject? GetDataObject() => s_data;
    public static void SetImage(Image image) => s_data = new DataObject(DataFormats.Bitmap, image);
    public static bool ContainsImage() => false;
    public static Image? GetImage() => null;
    public static bool ContainsFileDropList() => false;
    public static void Clear() => s_data = null;

    private static async Task SetNativeText(string text)
    {
        if (Avalonia.Application.Current?.ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime { MainWindow: { } w } && w.Clipboard is { } cb)
        {
            await Avalonia.Input.Platform.ClipboardExtensions.SetTextAsync(cb, text);
        }
    }
}

public class DataObject : IDataObject
{
    private readonly Dictionary<string, object?> _data = [];
    public DataObject() { }
    public DataObject(object data) { _data[data.GetType().FullName!] = data; if (data is string s) _data[DataFormats.UnicodeText] = s; }
    public DataObject(string format, object data) { _data[format] = data; if (format is "Text" or "UnicodeText") { _data["Text"] = data; _data["UnicodeText"] = data; } }
    public object? GetData(string format) => _data.TryGetValue(format, out object? v) ? v : null;
    public object? GetData(Type format) => GetData(format.FullName!);
    public bool GetDataPresent(string format) => _data.ContainsKey(format);
    public bool GetDataPresent(Type format) => GetDataPresent(format.FullName!);
    public string[] GetFormats() => [.. _data.Keys];
    public void SetData(object? data) { if (data is not null) _data[data.GetType().FullName!] = data; }
    public void SetData(string format, object? data) => _data[format] = data;
    public void SetData(string format, bool autoConvert, object? data) => _data[format] = data;
    public void SetData(Type format, object? data) => _data[format.FullName!] = data;
    public void SetText(string textData) => SetData(DataFormats.UnicodeText, textData);
    public string GetText() => GetData(DataFormats.UnicodeText) as string ?? "";
    public bool ContainsText() => GetDataPresent(DataFormats.UnicodeText);
    public void SetFileDropList(System.Collections.Specialized.StringCollection filePaths) => SetData(DataFormats.FileDrop, filePaths.Cast<string>().ToArray());
}

public static class DataFormats
{
    public const string Text = "Text";
    public const string UnicodeText = "UnicodeText";
    public const string FileDrop = "FileDrop";
    public const string Bitmap = "Bitmap";
    public const string Html = "HTML Format";
    public const string Rtf = "Rich Text Format";
    public const string StringFormat = "System.String";
}
