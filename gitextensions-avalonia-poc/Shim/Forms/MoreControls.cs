using System.Collections;
using System.ComponentModel;
using Avalonia.Layout;
using AC = Avalonia.Controls;
using AM = Avalonia.Media;

namespace System.Windows.Forms;

public class RichTextBox : TextBoxBase
{
    public RichTextBox() { Multiline = true; }
    protected override Size DefaultSize => new(100, 96);
    public string Rtf { get => Text; set => Text = value; }
    public string SelectedRtf { get => SelectedText; set => SelectedText = value; }
    public int[] SelectionTabs { get; set; } = [];
    public string UndoActionName => "";
    public string RedoActionName => "";
    public Color SelectionColor { get; set; }
    public Color SelectionBackColor { get; set; }
    public Font? SelectionFont { get; set; }
    public HorizontalAlignment SelectionAlignment { get; set; }
    public bool DetectUrls { get; set; } = true;
    public RichTextBoxScrollBars ScrollBars { get; set; } = RichTextBoxScrollBars.Both;
    public float ZoomFactor { get; set; } = 1f;
    public bool AutoWordSelection { get; set; }
    public int BulletIndent { get; set; }
    public bool EnableAutoDragDrop { get; set; }
    public int RightMargin { get; set; }
    public int SelectionIndent { get; set; }
    public int SelectionHangingIndent { get; set; }
    public int SelectionCharOffset { get; set; }
    public bool SelectionProtected { get; set; }
    public int Find(string str) => Text.IndexOf(str, StringComparison.Ordinal);
    public int Find(string str, RichTextBoxFinds options) => Find(str);
    public int Find(string str, int start, RichTextBoxFinds options) => Text.IndexOf(str, start, StringComparison.Ordinal);
    public void LoadFile(string path) => Text = File.ReadAllText(path);
    public void SaveFile(string path) => File.WriteAllText(path, Text);
    public event LinkClickedEventHandler? LinkClicked;
    public event EventHandler? SelectionChanged;
    public event ContentsResizedEventHandler? ContentsResized;
    public event EventHandler? VScroll;
    public event EventHandler? HScroll;
    protected virtual void OnLinkClicked(LinkClickedEventArgs e) => LinkClicked?.Invoke(this, e);
    protected virtual void OnSelectionChanged(EventArgs e) => SelectionChanged?.Invoke(this, e);
}

public class LinkClickedEventArgs : EventArgs
{
    public LinkClickedEventArgs(string? linkText) { LinkText = linkText; }
    public LinkClickedEventArgs(string? linkText, int linkStart, int linkLength) : this(linkText) { LinkStart = linkStart; LinkLength = linkLength; }
    public string? LinkText { get; }
    public int LinkStart { get; }
    public int LinkLength { get; }
}
public delegate void LinkClickedEventHandler(object? sender, LinkClickedEventArgs e);
public class ContentsResizedEventArgs : EventArgs
{
    public ContentsResizedEventArgs(Rectangle newRectangle) { NewRectangle = newRectangle; }
    public Rectangle NewRectangle { get; }
}
public delegate void ContentsResizedEventHandler(object? sender, ContentsResizedEventArgs e);

// =====================================================================================================
public abstract class ListControl : Control
{
    public object? DataSource { get; set; }
    public string DisplayMember { get; set; } = "";
    public string ValueMember { get; set; } = "";
    public bool FormattingEnabled { get; set; }
    public string FormatString { get; set; } = "";
    public abstract int SelectedIndex { get; set; }
    public object? SelectedValue { get; set; }
    public string GetItemText(object? item)
    {
        if (item is null) return "";
        if (!string.IsNullOrEmpty(DisplayMember) && item.GetType().GetProperty(DisplayMember) is { } p) return p.GetValue(item)?.ToString() ?? "";
        return Format?.Invoke(item) ?? item.ToString() ?? "";
    }
    internal Func<object, string?>? Format;
    public event EventHandler? SelectedValueChanged;
    public event EventHandler? DataSourceChanged;
    public event EventHandler? DisplayMemberChanged;
    public event ListControlConvertEventHandler? FormatEventHandler;
    protected virtual void OnSelectedValueChanged(EventArgs e) => SelectedValueChanged?.Invoke(this, e);
}

public class ListControlConvertEventArgs : ConvertEventArgs
{
    public ListControlConvertEventArgs(object? value, Type? desiredType, object? listItem) : base(value, desiredType) { ListItem = listItem; }
    public object? ListItem { get; }
}
public class ConvertEventArgs : EventArgs
{
    public ConvertEventArgs(object? value, Type? desiredType) { Value = value; DesiredType = desiredType; }
    public object? Value { get; set; }
    public Type? DesiredType { get; }
}
public delegate void ListControlConvertEventHandler(object? sender, ListControlConvertEventArgs e);

/// <summary>Observable item collection used by ComboBox/ListBox.</summary>
public class ObjectItemCollection : IList
{
    private readonly List<object> _items = [];
    internal event Action? Changed;
    public int Count => _items.Count;
    public object this[int index] { get => _items[index]; set { _items[index] = value; Changed?.Invoke(); } }
    public int Add(object item) { _items.Add(item); Changed?.Invoke(); return _items.Count - 1; }
    public void AddRange(object[] items) { _items.AddRange(items); Changed?.Invoke(); }
    public void AddRange(IEnumerable<object> items) { _items.AddRange(items); Changed?.Invoke(); }
    public void Insert(int index, object item) { _items.Insert(index, item); Changed?.Invoke(); }
    public void Remove(object item) { _items.Remove(item); Changed?.Invoke(); }
    public void RemoveAt(int index) { _items.RemoveAt(index); Changed?.Invoke(); }
    public void Clear() { _items.Clear(); Changed?.Invoke(); }
    public bool Contains(object item) => _items.Contains(item);
    public int IndexOf(object item) => _items.IndexOf(item);
    public void CopyTo(object[] array, int index) => _items.CopyTo(array, index);
    public IEnumerator GetEnumerator() => _items.GetEnumerator();
    int IList.Add(object? value) => Add(value!);
    bool IList.Contains(object? value) => value is not null && Contains(value);
    int IList.IndexOf(object? value) => value is null ? -1 : IndexOf(value);
    void IList.Insert(int index, object? value) => Insert(index, value!);
    void IList.Remove(object? value) { if (value is not null) Remove(value); }
    bool IList.IsFixedSize => false;
    bool IList.IsReadOnly => false;
    object? IList.this[int index] { get => this[index]; set => this[index] = value!; }
    void ICollection.CopyTo(Array array, int index) => ((ICollection)_items).CopyTo(array, index);
    bool ICollection.IsSynchronized => false;
    object ICollection.SyncRoot => this;
    internal IReadOnlyList<object> Items => _items;
}

public class ComboBox : ListControl
{
    private int _selectedIndex = -1;
    private ComboBoxStyle _dropDownStyle = ComboBoxStyle.DropDown;
    private bool _syncing;
    protected override Size DefaultSize => new(121, 23);
    public ComboBox()
    {
        Items = new ObjectCollection(this);
        Items.Changed += SyncItems;
    }

    public ObjectCollection Items { get; }
    public ComboBoxStyle DropDownStyle { get => _dropDownStyle; set { _dropDownStyle = value; DropDownStyleChanged?.Invoke(this, EventArgs.Empty); } }
    public int DropDownWidth { get; set; } = 121;
    public int DropDownHeight { get; set; } = 106;
    public int MaxDropDownItems { get; set; } = 8;
    public bool DroppedDown { get => (ContentNative as AC.ComboBox)?.IsDropDownOpen ?? false; set { if (ContentNative is AC.ComboBox c) c.IsDropDownOpen = value; } }
    public int ItemHeight { get; set; } = 15;
    public bool IntegralHeight { get; set; } = true;
    public bool Sorted { get; set; }
    public int MaxLength { get; set; }
    public FlatStyle FlatStyle { get; set; }
    public DrawMode DrawMode { get; set; }
    public AutoCompleteMode AutoCompleteMode { get; set; }
    public AutoCompleteSource AutoCompleteSource { get; set; }
    public AutoCompleteStringCollection AutoCompleteCustomSource { get; set; } = [];
    public int SelectionStart { get; set; }
    public int SelectionLength { get; set; }
    public string SelectedText { get; set; } = "";
    public void SelectAll() { }
    public void Select(int start, int length) { }
    public void BeginUpdate() { }
    public void EndUpdate() { }
    public int FindString(string? s) => Items.Items.ToList().FindIndex(i => GetItemText(i).StartsWith(s ?? "", StringComparison.OrdinalIgnoreCase));
    public int FindString(string? s, int startIndex) => FindString(s);
    public int FindStringExact(string? s) => Items.Items.ToList().FindIndex(i => string.Equals(GetItemText(i), s, StringComparison.OrdinalIgnoreCase));
    public int FindStringExact(string? s, int startIndex, bool ignoreCase = true) => FindStringExact(s);
    public int GetItemHeight(int index) => ItemHeight;

    public override int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            if (_selectedIndex == value) return;
            _selectedIndex = value;
            if (value >= 0 && value < Items.Count) base.Text = GetItemText(Items[value]);
            SyncSelection();
            OnSelectedIndexChanged(EventArgs.Empty);
            OnSelectedValueChanged(EventArgs.Empty);
        }
    }

    public object? SelectedItem
    {
        get => _selectedIndex >= 0 && _selectedIndex < Items.Count ? Items[_selectedIndex] : null;
        set => SelectedIndex = value is null ? -1 : Items.IndexOf(value);
    }

    public override string Text
    {
        get => _dropDownStyle == ComboBoxStyle.DropDownList ? (SelectedItem is { } s ? GetItemText(s) : "") : base.Text;
        set
        {
            int idx = FindStringExact(value);
            if (idx >= 0 && _dropDownStyle == ComboBoxStyle.DropDownList) { SelectedIndex = idx; return; }
            base.Text = value;
            if (ContentNative is AC.ComboBox c && !_syncing) c.PlaceholderText = value;
        }
    }

    internal override AC.Control? CreateContentNative()
    {
        AC.ComboBox c = new() { MinHeight = 0, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch, Padding = new Avalonia.Thickness(4, 1) };
        c.SelectionChanged += (_, _) =>
        {
            if (_syncing) return;
            SelectedIndex = c.SelectedIndex;
            SelectionChangeCommitted?.Invoke(this, EventArgs.Empty);
        };
        c.DropDownOpened += (_, _) => DropDown?.Invoke(this, EventArgs.Empty);
        c.DropDownClosed += (_, _) => DropDownClosed?.Invoke(this, EventArgs.Empty);
        return c;
    }

    internal override void OnNativeCreated() { SyncItems(); }

    private void SyncItems()
    {
        if (ContentNative is not AC.ComboBox c) return;
        _syncing = true;
        c.ItemsSource = Items.Items.Select(GetItemText).ToList();
        c.SelectedIndex = _selectedIndex;
        if (_selectedIndex < 0) c.PlaceholderText = base.Text;
        _syncing = false;
    }

    private void SyncSelection()
    {
        if (ContentNative is not AC.ComboBox c) return;
        _syncing = true;
        c.SelectedIndex = _selectedIndex;
        _syncing = false;
    }

    internal override Size GetPreferredSizeCore(Size proposedSize) => new(Width, Font.Height + 8);

    protected virtual void OnSelectedIndexChanged(EventArgs e) => SelectedIndexChanged?.Invoke(this, e);
    protected virtual void OnDropDown(EventArgs e) => DropDown?.Invoke(this, e);
    public event EventHandler? SelectedIndexChanged;
    public event EventHandler? SelectionChangeCommitted;
    public event EventHandler? DropDown;
    public event EventHandler? DropDownClosed;
    public event EventHandler? DropDownStyleChanged;
    public event EventHandler? TextUpdate;
    public event DrawItemEventHandler? DrawItem;
    public event MeasureItemEventHandler? MeasureItem;

    public class ObjectCollection : ObjectItemCollection
    {
        public ObjectCollection(ComboBox owner) { }
    }
}

public class DrawItemEventArgs : EventArgs
{
    public DrawItemEventArgs(Graphics graphics, Font? font, Rectangle rect, int index, DrawItemState state) { Graphics = graphics; Font = font; Bounds = rect; Index = index; State = state; }
    public DrawItemEventArgs(Graphics graphics, Font? font, Rectangle rect, int index, DrawItemState state, Color foreColor, Color backColor) : this(graphics, font, rect, index, state) { ForeColor = foreColor; BackColor = backColor; }
    public Graphics Graphics { get; }
    public Font? Font { get; }
    public Rectangle Bounds { get; }
    public int Index { get; }
    public DrawItemState State { get; }
    public Color ForeColor { get; } = SystemColors.WindowText;
    public Color BackColor { get; } = SystemColors.Window;
    public virtual void DrawBackground() => Graphics.FillRectangle(new SolidBrush(BackColor), Bounds);
    public virtual void DrawFocusRectangle() { }
}
public delegate void DrawItemEventHandler(object? sender, DrawItemEventArgs e);
public class MeasureItemEventArgs : EventArgs
{
    public MeasureItemEventArgs(Graphics graphics, int index, int itemHeight) { Graphics = graphics; Index = index; ItemHeight = itemHeight; }
    public Graphics Graphics { get; }
    public int Index { get; }
    public int ItemHeight { get; set; }
    public int ItemWidth { get; set; }
}
public delegate void MeasureItemEventHandler(object? sender, MeasureItemEventArgs e);

public class PictureBox : Control, ISupportInitialize
{
    public void BeginInit() { }
    public void EndInit() { }
    private Image? _image;
    protected override Size DefaultSize => new(100, 50);
    public Image? Image { get => _image; set { _image = value; Invalidate(); } }
    public Image? ErrorImage { get; set; }
    public Image? InitialImage { get; set; }
    public PictureBoxSizeMode SizeMode { get; set; }
    public BorderStyle BorderStyle { get; set; }
    public string? ImageLocation { get; set; }
    public void Load(string url) { }
    protected override void OnPaint(PaintEventArgs e)
    {
        if (_image is not null)
        {
            Rectangle r = SizeMode switch
            {
                PictureBoxSizeMode.StretchImage => ClientRectangle,
                PictureBoxSizeMode.CenterImage => new Rectangle((Width - _image.Width) / 2, (Height - _image.Height) / 2, _image.Width, _image.Height),
                PictureBoxSizeMode.Zoom => Zoom(_image.Size, ClientSize),
                _ => new Rectangle(0, 0, _image.Width, _image.Height),
            };
            e.Graphics.DrawImage(_image, r);
        }
        base.OnPaint(e);
    }
    private static Rectangle Zoom(Size img, Size box)
    {
        double s = Math.Min(box.Width / (double)Math.Max(1, img.Width), box.Height / (double)Math.Max(1, img.Height));
        int w = (int)(img.Width * s), h = (int)(img.Height * s);
        return new Rectangle((box.Width - w) / 2, (box.Height - h) / 2, w, h);
    }
    internal override Size GetPreferredSizeCore(Size proposedSize) => _image?.Size ?? Size;
}

public class ProgressBar : Control
{
    private int _value;
    protected override Size DefaultSize => new(100, 23);
    public int Minimum { get; set; }
    public int Maximum { get; set; } = 100;
    public int Value { get => _value; set { _value = value; if (ContentNative is AC.ProgressBar p) p.Value = value; } }
    public int Step { get; set; } = 10;
    public ProgressBarStyle Style { get; set { field = value; if (ContentNative is AC.ProgressBar p) p.IsIndeterminate = value == ProgressBarStyle.Marquee; } }
    public int MarqueeAnimationSpeed { get; set; } = 100;
    public void PerformStep() => Value = Math.Min(Maximum, _value + Step);
    public void Increment(int value) => Value = Math.Min(Maximum, _value + value);
    internal override AC.Control? CreateContentNative() => new AC.ProgressBar { Minimum = Minimum, Maximum = Maximum, Value = _value, MinHeight = 0, IsIndeterminate = Style == ProgressBarStyle.Marquee };
}

public abstract class UpDownBase : ContainerControl
{
    public void Select(int start, int length) { }
    public bool InterceptArrowKeys { get; set; } = true;
    public BorderStyle BorderStyle { get; set; } = BorderStyle.Fixed3D;
    public bool ReadOnly { get; set; }
    public HorizontalAlignment TextAlign { get; set; }
    public LeftRightAlignment UpDownAlign { get; set; }
    public abstract void UpButton();
    public abstract void DownButton();
}

public class NumericUpDown : UpDownBase, ISupportInitialize
{
    private decimal _value;
    private bool _syncing;
    protected override Size DefaultSize => new(120, 23);
    public decimal Minimum { get; set; }
    public decimal Maximum { get; set; } = 100;
    public decimal Increment { get; set; } = 1;
    public int DecimalPlaces { get; set; }
    public bool Hexadecimal { get; set; }
    public bool ThousandsSeparator { get; set; }
    public decimal Value
    {
        get => _value;
        set
        {
            if (_value == value) return;
            _value = value;
            if (ContentNative is AC.NumericUpDown n && !_syncing) { _syncing = true; n.Value = value; _syncing = false; }
            OnValueChanged(EventArgs.Empty);
        }
    }
    internal override AC.Control? CreateContentNative()
    {
        AC.NumericUpDown n = new() { Minimum = Minimum, Maximum = Maximum, Increment = Increment, Value = _value, MinHeight = 0, Padding = new Avalonia.Thickness(2, 0) };
        n.ValueChanged += (_, e) => { if (_syncing) return; _syncing = true; Value = e.NewValue ?? 0; _syncing = false; };
        return n;
    }
    public void BeginInit() { }
    public void EndInit() { if (ContentNative is AC.NumericUpDown n) { n.Minimum = Minimum; n.Maximum = Maximum; n.Increment = Increment; } }
    public override void UpButton() => Value = Math.Min(Maximum, _value + Increment);
    public override void DownButton() => Value = Math.Max(Minimum, _value - Increment);
    protected virtual void OnValueChanged(EventArgs e) => ValueChanged?.Invoke(this, e);
    public event EventHandler? ValueChanged;
}
