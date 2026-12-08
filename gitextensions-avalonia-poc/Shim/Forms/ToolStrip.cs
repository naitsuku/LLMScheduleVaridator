using System.ComponentModel;
using Avalonia.Layout;
using AC = Avalonia.Controls;
using AM = Avalonia.Media;

namespace System.Windows.Forms;

/// <summary>Base of menu / toolbar items. Items are a model; ToolStrip and ContextMenuStrip build Avalonia visuals from it.</summary>
public abstract class ToolStripItem : Component
{
    private string _text = "";
    private bool _enabled = true;
    private bool _visible = true;
    private Image? _image;
    protected ToolStripItem() { }
    protected ToolStripItem(string? text, Image? image, EventHandler? onClick) : this(text, image, onClick, null) { }
    protected ToolStripItem(string? text, Image? image, EventHandler? onClick, string? name)
    {
        _text = text ?? "";
        _image = image;
        Name = name ?? "";
        if (onClick is not null) Click += onClick;
    }

    public bool IsDisposed { get; private set; }
    protected override void Dispose(bool disposing) { IsDisposed = true; base.Dispose(disposing); }
    public string Name { get; set; } = "";
    public virtual string? Text { get => _text; set { _text = value ?? ""; Changed(); TextChanged?.Invoke(this, EventArgs.Empty); } }
    public virtual bool Enabled { get => _enabled; set { _enabled = value; Changed(); EnabledChanged?.Invoke(this, EventArgs.Empty); } }
    public bool Visible { get => _visible && (Owner?.Visible ?? true); set { _visible = value; Changed(); VisibleChanged?.Invoke(this, EventArgs.Empty); } }
    public bool Available { get => _visible; set => Visible = value; }
    internal bool VisibleSelf => _visible;
    public virtual Image? Image { get => _image; set { _image = value; Changed(); } }
    public object? Tag { get; set; }
    // WinForms: when AutoToolTip is on (default for buttons) and no tooltip was set, the (mnemonic-free) Text is used.
    public string? ToolTipText { get => field ?? (AutoToolTip ? TextMetrics.StripMnemonic(Text) : null); set; }
    public bool AutoToolTip { get; set; } = true;
    public ToolStripItemDisplayStyle DisplayStyle { get; set; } = ToolStripItemDisplayStyle.ImageAndText;
    public ToolStripItemImageScaling ImageScaling { get; set; } = ToolStripItemImageScaling.SizeToFit;
    public ContentAlignment ImageAlign { get; set; } = ContentAlignment.MiddleCenter;
    public ContentAlignment TextAlign { get; set; } = ContentAlignment.MiddleCenter;
    public TextImageRelation TextImageRelation { get; set; } = TextImageRelation.ImageBeforeText;
    public Color ImageTransparentColor { get; set; }
    public int ImageIndex { get; set; } = -1;
    public string ImageKey { get; set; } = "";
    public virtual Font Font { get; set; } = SystemFonts.MenuFont;
    public virtual Color ForeColor { get; set; } = SystemColors.ControlText;
    public virtual Color BackColor { get; set; } = SystemColors.Control;
    public ToolStripItemAlignment Alignment { get; set; }
    public ToolStripItemOverflow Overflow { get; set; }
    public MergeAction MergeAction { get; set; }
    public int MergeIndex { get; set; } = -1;
    public bool AutoSize { get; set; } = true;
    public Size Size { get; set; } = new(23, 22);
    public int Width { get => Size.Width; set => Size = new Size(value, Size.Height); }
    public int Height { get => Size.Height; set => Size = new Size(Size.Width, value); }
    public Padding Margin { get; set; }
    public Padding Padding { get; set; }
    public AnchorStyles Anchor { get; set; }
    public DockStyle Dock { get; set; }
    public RightToLeft RightToLeft { get; set; }
    public bool RightToLeftAutoMirrorImage { get; set; }
    public string? AccessibleName { get; set; }
    public string? AccessibleDescription { get; set; }
    public AccessibleRole AccessibleRole { get; set; }
    public bool Selected => false;
    public bool Pressed => false;
    public bool CanSelect => true;
    public bool IsOnDropDown => Owner is ToolStripDropDown;
    public bool IsOnOverflow => false;
    public Rectangle Bounds => new(Point.Empty, Size);
    public Rectangle ContentRectangle => Bounds;
    public ToolStripItemPlacement Placement => ToolStripItemPlacement.Main;
    public ToolStrip? Owner { get; internal set; }
    public ToolStripItem? OwnerItem { get; internal set; }
    public ToolStrip? GetCurrentParent() => Owner;
    public virtual Size GetPreferredSize(Size constrainingSize) => Size;
    public void PerformClick() { if (Enabled) OnClick(EventArgs.Empty); }
    public void Select() { }
    public void Invalidate() => Changed();
    internal void Changed() => Owner?.ItemsChanged();

    protected virtual void OnClick(EventArgs e) => Click?.Invoke(this, e);
    internal void RaiseClick() => OnClick(EventArgs.Empty);
    protected virtual void OnPaint(PaintEventArgs e) => Paint?.Invoke(this, e);
    public event EventHandler? Click;
    public event EventHandler? DoubleClick;
    public event EventHandler? TextChanged;
    public event EventHandler? EnabledChanged;
    public event EventHandler? VisibleChanged;
    public event EventHandler? MouseEnter;
    public event EventHandler? MouseLeave;
    public event EventHandler? MouseHover;
    public event MouseEventHandler? MouseDown;
    public event MouseEventHandler? MouseUp;
    public event MouseEventHandler? MouseMove;
    public event PaintEventHandler? Paint;
    public event EventHandler? OwnerChanged;
    public event EventHandler? AvailableChanged;
    public event EventHandler? CheckedChangedProxy;
}

public class ToolStripItemCollection : ArrangedElementCollectionShim
{
    private readonly ToolStrip? _owner;
    private readonly ToolStripItem? _ownerItem;
    internal ToolStripItemCollection(ToolStrip? owner, ToolStripItem? ownerItem) { _owner = owner; _ownerItem = ownerItem; }
    public ToolStripItemCollection(ToolStrip owner, ToolStripItem[] value) : this(owner, (ToolStripItem?)null) { AddRange(value); }

    public new ToolStripItem this[int index] => (ToolStripItem)List[index]!;
    public ToolStripItem? this[string key] => List.Cast<ToolStripItem>().FirstOrDefault(i => i.Name == key);
    public ToolStripItem Add(string? text) => Add(text, null, null);
    public ToolStripItem Add(Image? image) => Add(null, image, null);
    public ToolStripItem Add(string? text, Image? image) => Add(text, image, null);
    public ToolStripItem Add(string? text, Image? image, EventHandler? onClick)
    {
        ToolStripItem item = _owner is ToolStripDropDown || _ownerItem is not null ? new ToolStripMenuItem(text, image, onClick) : new ToolStripButton(text, image, onClick);
        Add(item);
        return item;
    }
    public int Add(ToolStripItem value) { Attach(value); List.Add(value); _owner?.ItemsChanged(); _owner?.RaiseItemAdded(value); return List.Count - 1; }
    public void AddRange(params ToolStripItem[] toolStripItems) { foreach (ToolStripItem i in toolStripItems) { Attach(i); List.Add(i); } _owner?.ItemsChanged(); }
    public void AddRange(ToolStripItemCollection toolStripItems) => AddRange(toolStripItems.Cast<ToolStripItem>().ToArray());
    public void Insert(int index, ToolStripItem value) { Attach(value); List.Insert(index, value); _owner?.ItemsChanged(); }
    public void Remove(ToolStripItem value) { List.Remove(value); _owner?.ItemsChanged(); }
    public void RemoveAt(int index) { List.RemoveAt(index); _owner?.ItemsChanged(); }
    public void RemoveByKey(string key) { if (this[key] is { } i) Remove(i); }
    public void Clear() { List.Clear(); _owner?.ItemsChanged(); }
    public bool Contains(ToolStripItem value) => List.Contains(value);
    public bool ContainsKey(string key) => this[key] is not null;
    public int IndexOf(ToolStripItem value) => List.IndexOf(value);
    public int IndexOfKey(string key) => this[key] is { } i ? IndexOf(i) : -1;
    public ToolStripItem[] Find(string key, bool searchAllChildren) => List.Cast<ToolStripItem>().Where(i => i.Name == key).ToArray();
    public void CopyTo(ToolStripItem[] array, int index) => List.CopyTo(array, index);

    private void Attach(ToolStripItem i)
    {
        if (_owner is not null) i.Owner = _owner;
        if (_ownerItem is not null) i.OwnerItem = _ownerItem;
    }
}

public abstract class ArrangedElementCollectionShim : IList
{
    internal ArrayList List { get; } = [];
    public int Count => List.Count;
    public bool IsReadOnly => false;
    public IEnumerator GetEnumerator() => List.ToArray().GetEnumerator();
    int IList.Add(object? value) => List.Add(value);
    bool IList.Contains(object? value) => List.Contains(value);
    int IList.IndexOf(object? value) => List.IndexOf(value);
    void IList.Insert(int index, object? value) => List.Insert(index, value);
    void IList.Remove(object? value) => List.Remove(value);
    void IList.RemoveAt(int index) => List.RemoveAt(index);
    void IList.Clear() => List.Clear();
    bool IList.IsFixedSize => false;
    object? IList.this[int index] { get => List[index]; set => List[index] = value; }
    public void CopyTo(Array array, int index) => List.CopyTo(array, index);
    bool ICollection.IsSynchronized => false;
    object ICollection.SyncRoot => this;
    public object? this[int index] => List[index];
}

public class ToolStripSeparator : ToolStripItem
{
    public ToolStripSeparator() { Text = ""; }
}

public class ToolStripLabel : ToolStripItem
{
    public ToolStripLabel() { }
    public ToolStripLabel(string? text) : base(text, null, (EventHandler?)null) { }
    public ToolStripLabel(string? text, Image? image) : base(text, image, (EventHandler?)null) { }
    public bool IsLink { get; set; }
    public Color LinkColor { get; set; }
    public Color ActiveLinkColor { get; set; }
    public Color VisitedLinkColor { get; set; }
    public LinkBehavior LinkBehavior { get; set; }
    public bool LinkVisited { get; set; }
}

public class ToolStripStatusLabel : ToolStripLabel
{
    public ToolStripStatusLabel() { }
    public ToolStripStatusLabel(string? text) : base(text) { }
    public bool Spring { get; set; }
    public ToolStripStatusLabelBorderSides BorderSides { get; set; }
    public Border3DStyle BorderStyle { get; set; }
}

public class ToolStripButton : ToolStripItem
{
    private bool _checked;
    public ToolStripButton() { }
    public ToolStripButton(string? text) : base(text, null, (EventHandler?)null) { }
    public ToolStripButton(Image? image) : base(null, image, (EventHandler?)null) { }
    public ToolStripButton(string? text, Image? image) : base(text, image, (EventHandler?)null) { }
    public ToolStripButton(string? text, Image? image, EventHandler? onClick) : base(text, image, onClick) { }
    public ToolStripButton(string? text, Image? image, EventHandler? onClick, string? name) : base(text, image, onClick, name) { }
    public bool CheckOnClick { get; set; }
    public bool Checked { get => _checked; set { _checked = value; Changed(); CheckedChanged?.Invoke(this, EventArgs.Empty); } }
    public CheckState CheckState { get => _checked ? CheckState.Checked : CheckState.Unchecked; set => Checked = value != CheckState.Unchecked; }
    protected override void OnClick(EventArgs e) { if (CheckOnClick) Checked = !Checked; base.OnClick(e); }
    public event EventHandler? CheckedChanged;
    public event EventHandler? CheckStateChanged;
}

public abstract class ToolStripDropDownItem : ToolStripItem
{
    private ToolStripDropDown? _dropDown;
    protected ToolStripDropDownItem() { }
    protected ToolStripDropDownItem(string? text, Image? image, EventHandler? onClick) : base(text, image, onClick) { }
    protected ToolStripDropDownItem(string? text, Image? image, EventHandler? onClick, string? name) : base(text, image, onClick, name) { }
    protected ToolStripDropDownItem(string? text, Image? image, params ToolStripItem[]? dropDownItems) : base(text, image, (EventHandler?)null) { if (dropDownItems is not null) DropDownItems.AddRange(dropDownItems); }

    public ToolStripDropDown DropDown { get => _dropDown ??= CreateDefaultDropDown(); set => _dropDown = value; }
    protected virtual ToolStripDropDown CreateDefaultDropDown() => new ToolStripDropDownMenu { OwnerItemInternal = this };
    public ToolStripItemCollection DropDownItems => DropDown.Items;
    public bool HasDropDownItems => _dropDown is not null && _dropDown.Items.Count > 0;
    public bool HasDropDown => _dropDown is not null;
    public bool DropDownOpened => false;
    public ToolStripDropDownDirection DropDownDirection { get; set; }
    public void ShowDropDown() { }
    public void HideDropDown() { }
    internal void RaiseDropDownOpening() { OnDropDownOpening(EventArgs.Empty); DropDownOpening?.Invoke(this, EventArgs.Empty); }
    internal void RaiseDropDownOpened() => DropDownOpenedEvent?.Invoke(this, EventArgs.Empty);
    protected virtual void OnDropDownOpening(EventArgs e) { }
    protected virtual void OnDropDownShow(EventArgs e) { }
    protected virtual void OnDropDownHide(EventArgs e) { }
    protected virtual void OnDropDownClosed(EventArgs e) => DropDownClosed?.Invoke(this, e);
    public event EventHandler? DropDownOpening;
    public event EventHandler? DropDownClosed;
    public event ToolStripItemClickedEventHandler? DropDownItemClicked;
    public event EventHandler? DropDownOpenedEvent;
}

public class ToolStripMenuItem : ToolStripDropDownItem
{
    private bool _checked;
    public ToolStripMenuItem() { }
    public ToolStripMenuItem(string? text) : base(text, null, (EventHandler?)null) { }
    public ToolStripMenuItem(Image? image) : base(null, image, (EventHandler?)null) { }
    public ToolStripMenuItem(string? text, Image? image) : base(text, image, (EventHandler?)null) { }
    public ToolStripMenuItem(string? text, Image? image, EventHandler? onClick) : base(text, image, onClick) { }
    public ToolStripMenuItem(string? text, Image? image, EventHandler? onClick, string? name) : base(text, image, onClick, name) { }
    public ToolStripMenuItem(string? text, Image? image, params ToolStripItem[]? dropDownItems) : base(text, image, dropDownItems) { }
    public ToolStripMenuItem(string? text, Image? image, EventHandler? onClick, Keys shortcutKeys) : base(text, image, onClick) { ShortcutKeys = shortcutKeys; }
    public bool Checked { get => _checked; set { _checked = value; Changed(); CheckedChanged?.Invoke(this, EventArgs.Empty); CheckStateChanged?.Invoke(this, EventArgs.Empty); } }
    public CheckState CheckState { get => _checked ? CheckState.Checked : CheckState.Unchecked; set => Checked = value != CheckState.Unchecked; }
    public bool CheckOnClick { get; set; }
    public Keys ShortcutKeys { get; set; }
    public string? ShortcutKeyDisplayString { get; set; }
    public bool ShowShortcutKeys { get; set; } = true;
    public bool IsMdiWindowListEntry => false;
    protected override void OnClick(EventArgs e) { if (CheckOnClick) Checked = !Checked; base.OnClick(e); }
    public event EventHandler? CheckedChanged;
    public event EventHandler? CheckStateChanged;
}

public class ToolStripSplitButton : ToolStripDropDownItem
{
    public bool DropDownButtonPressed => DropDown.Visible;
    public ToolStripSplitButton() { }
    public ToolStripSplitButton(string? text) : base(text, null, (EventHandler?)null) { }
    public ToolStripSplitButton(string? text, Image? image) : base(text, image, (EventHandler?)null) { }
    public ToolStripSplitButton(string? text, Image? image, EventHandler? onClick) : base(text, image, onClick) { }
    public ToolStripItem? DefaultItem { get; set; }
    public bool AutoToolTip2 { get; set; }
    public int DropDownButtonWidth { get; set; } = 11;
    public bool ButtonPressed => false;
    public bool ButtonSelected => false;
    public void PerformButtonClick() => PerformClick();
    public event EventHandler? ButtonClick;
    public event EventHandler? ButtonDoubleClick;
    public event EventHandler? DefaultItemChanged;
}

public class ToolStripDropDownButton : ToolStripDropDownItem
{
    public ToolStripDropDownButton() { }
    public ToolStripDropDownButton(string? text) : base(text, null, (EventHandler?)null) { }
    public ToolStripDropDownButton(string? text, Image? image) : base(text, image, (EventHandler?)null) { }
    public ToolStripDropDownButton(string? text, Image? image, params ToolStripItem[]? dropDownItems) : base(text, image, dropDownItems) { }
    public bool ShowDropDownArrow { get; set; } = true;
}

public class ToolStripControlHost : ToolStripItem
{
    public ToolStripControlHost(Control c) { Control = c; }
    public ToolStripControlHost(Control c, string name) : this(c) { Name = name; }
    public Control Control { get; }
    public override string? Text { get => Control.Text; set => Control.Text = value; }
    public bool Focused => Control.Focused;
    public void Focus() => Control.Focus();
    public event EventHandler? GotFocus;
    public event EventHandler? LostFocus;
    public event KeyEventHandler? KeyDown;
    public event KeyEventHandler? KeyUp;
    public event KeyPressEventHandler? KeyPress;
    public event EventHandler? Enter;
    public event EventHandler? Leave;
    public event EventHandler? Validated;
    public event CancelEventHandler? Validating;
}

public class ToolStripComboBox : ToolStripControlHost
{
    public ToolStripComboBox() : base(new ComboBox()) { }
    public ToolStripComboBox(string name) : this() { Name = name; }
    public ComboBox ComboBox => (ComboBox)Control;
    public ComboBox.ObjectCollection Items => ComboBox.Items;
    public int SelectedIndex { get => ComboBox.SelectedIndex; set => ComboBox.SelectedIndex = value; }
    public int SelectionStart { get => ComboBox.SelectionStart; set => ComboBox.SelectionStart = value; }
    public int SelectionLength { get => ComboBox.SelectionLength; set => ComboBox.SelectionLength = value; }
    public object? SelectedItem { get => ComboBox.SelectedItem; set => ComboBox.SelectedItem = value; }
    public ComboBoxStyle DropDownStyle { get => ComboBox.DropDownStyle; set => ComboBox.DropDownStyle = value; }
    public int DropDownWidth { get => ComboBox.DropDownWidth; set => ComboBox.DropDownWidth = value; }
    public int DropDownHeight { get => ComboBox.DropDownHeight; set => ComboBox.DropDownHeight = value; }
    public int MaxDropDownItems { get; set; }
    public bool DroppedDown { get => ComboBox.DroppedDown; set => ComboBox.DroppedDown = value; }
    public FlatStyle FlatStyle { get; set; }
    public AutoCompleteMode AutoCompleteMode { get; set; }
    public AutoCompleteSource AutoCompleteSource { get; set; }
    public AutoCompleteStringCollection AutoCompleteCustomSource { get; set; } = [];
    public bool Sorted { get; set; }
    public int MaxLength { get; set; }
    public void BeginUpdate() { }
    public void EndUpdate() { }
    public void SelectAll() { }
    public event EventHandler? SelectedIndexChanged { add => ComboBox.SelectedIndexChanged += value; remove => ComboBox.SelectedIndexChanged -= value; }
    public event EventHandler? DropDown { add => ComboBox.DropDown += value; remove => ComboBox.DropDown -= value; }
    public event EventHandler? DropDownClosed { add => ComboBox.DropDownClosed += value; remove => ComboBox.DropDownClosed -= value; }
    public event EventHandler? TextUpdate;
}

public class ToolStripTextBox : ToolStripControlHost
{
    public ToolStripTextBox() : base(new TextBox()) { }
    public ToolStripTextBox(string name) : this() { Name = name; }
    public TextBox TextBox => (TextBox)Control;
    public bool ReadOnly { get => TextBox.ReadOnly; set => TextBox.ReadOnly = value; }
    public int MaxLength { get => TextBox.MaxLength; set => TextBox.MaxLength = value; }
    public BorderStyle BorderStyle { get; set; }
    public HorizontalAlignment TextAlign { get; set; }
    public AutoCompleteMode AutoCompleteMode { get; set; }
    public AutoCompleteSource AutoCompleteSource { get; set; }
    public AutoCompleteStringCollection AutoCompleteCustomSource { get; set; } = [];
    public bool AcceptsReturn { get; set; }
    public void SelectAll() => TextBox.SelectAll();
    public void Clear() => TextBox.Clear();
    public event EventHandler? TextChanged2;
}

public class ToolStripItemClickedEventArgs : EventArgs
{
    public ToolStripItemClickedEventArgs(ToolStripItem? clickedItem) { ClickedItem = clickedItem; }
    public ToolStripItem? ClickedItem { get; }
}
public delegate void ToolStripItemClickedEventHandler(object? sender, ToolStripItemClickedEventArgs e);
public class ToolStripItemEventArgs : EventArgs
{
    public ToolStripItemEventArgs(ToolStripItem? item) { Item = item; }
    public ToolStripItem? Item { get; }
}
public delegate void ToolStripItemEventHandler(object? sender, ToolStripItemEventArgs e);
public class ToolStripDropDownClosingEventArgs : CancelEventArgs
{
    public ToolStripDropDownClosingEventArgs(ToolStripDropDownCloseReason reason) { CloseReason = reason; }
    public ToolStripDropDownCloseReason CloseReason { get; }
}
public delegate void ToolStripDropDownClosingEventHandler(object? sender, ToolStripDropDownClosingEventArgs e);
public class ToolStripDropDownClosedEventArgs : EventArgs
{
    public ToolStripDropDownClosedEventArgs(ToolStripDropDownCloseReason reason) { CloseReason = reason; }
    public ToolStripDropDownCloseReason CloseReason { get; }
}
public delegate void ToolStripDropDownClosedEventHandler(object? sender, ToolStripDropDownClosedEventArgs e);

/// <summary>Toolbar: rendered as a horizontal strip of native buttons/labels.</summary>
public class ToolStrip : ScrollableControl
{
    public ToolStrip() { Items = new ToolStripItemCollection(this, (ToolStripItem?)null); Dock = DockStyle.Top; }
    public ToolStrip(params ToolStripItem[] items) : this() { Items.AddRange(items); }
    protected override Size DefaultSize => new(100, 25);
    protected override Padding DefaultPadding => new(0, 0, 1, 0);
    public virtual ToolStripItemCollection Items { get; }
    public ToolStripGripStyle GripStyle { get; set; }
    // GitExtensions reads this non-public WinForms member through reflection (ToolStripEx).
    internal ToolStripGrip Grip { get; } = new();
    public Padding GripMargin { get; set; } = new(2);
    public Rectangle GripRectangle => Rectangle.Empty;
    public ToolStripLayoutStyle LayoutStyle { get; set; }
    public ToolStripRenderMode RenderMode { get; set; }
    public ToolStripRenderer? Renderer { get; set; }
    public bool ShowItemToolTips { get; set; } = true;
    public bool CanOverflow { get; set; } = true;
    public bool Stretch { get; set; }
    public ImageList? ImageList { get; set; }
    public Size ImageScalingSize { get; set; } = new(16, 16);
    public ToolStripTextDirection TextDirection { get; set; }
    public Orientation Orientation => Orientation.Horizontal;
    public bool AllowItemReorder { get; set; }
    public bool AllowMerge { get; set; } = true;
    public ToolStripDropDownDirection DefaultDropDownDirection { get; set; }
    public ToolStripOverflowButton OverflowButton { get; } = new();
    public ToolStripItem? GetItemAt(Point point) => null;
    public ToolStripItem? GetItemAt(int x, int y) => null;
    public event ToolStripItemClickedEventHandler? ItemClicked;
    public event ToolStripItemEventHandler? ItemAdded;
    public event ToolStripItemEventHandler? ItemRemoved;
    public event EventHandler? BeginDrag;
    public event EventHandler? EndDrag;
    protected virtual void OnItemClicked(ToolStripItemClickedEventArgs e) => ItemClicked?.Invoke(this, e);
    protected virtual void OnItemAdded(ToolStripItemEventArgs e) => ItemAdded?.Invoke(this, e);
    protected virtual void OnItemRemoved(ToolStripItemEventArgs e) => ItemRemoved?.Invoke(this, e);
    internal void RaiseItemAdded(ToolStripItem item) => OnItemAdded(new ToolStripItemEventArgs(item));
    internal void RaiseItemClicked(ToolStripItem item) => OnItemClicked(new ToolStripItemClickedEventArgs(item));

    internal virtual void ItemsChanged() { if (ContentNative is AC.Panel p) BuildStrip(p); }

    internal override AC.Control? CreateContentNative()
    {
        AC.StackPanel p = new() { Orientation = Avalonia.Layout.Orientation.Horizontal, Spacing = 2, Margin = new Avalonia.Thickness(2, 0) };
        BuildStrip(p);
        return p;
    }

    private void BuildStrip(AC.Panel p)
    {
        p.Children.Clear();
        foreach (ToolStripItem item in Items)
        {
            if (!item.VisibleSelf) continue;
            p.Children.Add(MenuBuilder.BuildToolItem(this, item));
        }
    }

    internal override Size GetPreferredSizeCore(Size proposedSize) => new(Width, 25);
}

public class ToolStripOverflowButton : ToolStripDropDownButton { }
public class ToolStripRenderer
{
    public static Image CreateDisabledImage(Image normalImage) => normalImage;
    protected virtual void OnRenderItemText(ToolStripItemTextRenderEventArgs e) { }
    protected virtual void OnRenderToolStripBorder(ToolStripRenderEventArgs e) { }
    protected virtual void OnRenderToolStripBackground(ToolStripRenderEventArgs e) { }
    protected virtual void OnRenderButtonBackground(ToolStripItemRenderEventArgs e) { }
    protected virtual void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e) { }
    protected virtual void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e) { }
    protected virtual void OnRenderArrow(ToolStripArrowRenderEventArgs e) { }
    protected virtual void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e) { }
    protected virtual void OnRenderImageMargin(ToolStripRenderEventArgs e) { }
    protected virtual void OnRenderDropDownButtonBackground(ToolStripItemRenderEventArgs e) { }
    protected virtual void OnRenderSplitButtonBackground(ToolStripItemRenderEventArgs e) { }
}
public class ToolStripProfessionalRenderer : ToolStripRenderer
{
    public ToolStripProfessionalRenderer() { }
    public ToolStripProfessionalRenderer(ProfessionalColorTable professionalColorTable) { }
    public bool RoundedEdges { get; set; } = true;
}
public class ToolStripSystemRenderer : ToolStripRenderer { }
public class ProfessionalColorTable
{
    public bool UseSystemColors { get; set; }
    public virtual Color MenuItemSelected => SystemColors.Highlight;
    public virtual Color ToolStripGradientBegin => SystemColors.Control;
    public virtual Color ToolStripGradientEnd => SystemColors.Control;
}
public class ToolStripRenderEventArgs : EventArgs
{
    public ToolStripRenderEventArgs(Graphics g, ToolStrip toolStrip) { Graphics = g; ToolStrip = toolStrip; }
    public Graphics Graphics { get; }
    public ToolStrip ToolStrip { get; }
    public Rectangle AffectedBounds => ToolStrip.ClientRectangle;
}
public class ToolStripItemRenderEventArgs : EventArgs
{
    public ToolStripItemRenderEventArgs(Graphics g, ToolStripItem item) { Graphics = g; Item = item; }
    public Graphics Graphics { get; }
    public ToolStripItem Item { get; }
    public ToolStrip? ToolStrip => Item.Owner;
}
public class ToolStripItemTextRenderEventArgs : ToolStripItemRenderEventArgs
{
    public ToolStripItemTextRenderEventArgs(Graphics g, ToolStripItem item, string? text, Rectangle textRectangle, Color textColor, Font? textFont, TextFormatFlags format) : base(g, item) { Text = text; TextRectangle = textRectangle; TextColor = textColor; TextFont = textFont; TextFormat = format; }
    public string? Text { get; set; }
    public Rectangle TextRectangle { get; set; }
    public Color TextColor { get; set; }
    public Font? TextFont { get; set; }
    public TextFormatFlags TextFormat { get; set; }
}
public class ToolStripItemImageRenderEventArgs : ToolStripItemRenderEventArgs
{
    public ToolStripItemImageRenderEventArgs(Graphics g, ToolStripItem item, Rectangle imageRectangle) : base(g, item) { ImageRectangle = imageRectangle; }
    public ToolStripItemImageRenderEventArgs(Graphics g, ToolStripItem item, Image? image, Rectangle imageRectangle) : this(g, item, imageRectangle) { Image = image; }
    public Image? Image { get; }
    public Rectangle ImageRectangle { get; }
}
public class ToolStripSeparatorRenderEventArgs : ToolStripItemRenderEventArgs
{
    public ToolStripSeparatorRenderEventArgs(Graphics g, ToolStripSeparator separator, bool vertical) : base(g, separator) { Vertical = vertical; }
    public bool Vertical { get; }
}
public class ToolStripArrowRenderEventArgs : EventArgs
{
    public ToolStripArrowRenderEventArgs(Graphics g, ToolStripItem? toolStripItem, Rectangle arrowRectangle, Color arrowColor, ArrowDirection arrowDirection) { Graphics = g; Item = toolStripItem; ArrowRectangle = arrowRectangle; ArrowColor = arrowColor; Direction = arrowDirection; }
    public Graphics Graphics { get; }
    public ToolStripItem? Item { get; }
    public Rectangle ArrowRectangle { get; set; }
    public Color ArrowColor { get; set; }
    public ArrowDirection Direction { get; set; }
}

public class MenuStrip : ToolStrip
{
    public MenuStrip() { Dock = DockStyle.Top; }
    protected override Size DefaultSize => new(200, 24);
    public ToolStripMenuItem? MdiWindowListItem { get; set; }

    internal override AC.Control? CreateContentNative()
    {
        AC.Menu m = new();
        ItemsChangedCore(m);
        return m;
    }

    internal override void ItemsChanged() { if (ContentNative is AC.Menu m) ItemsChangedCore(m); }
    private void ItemsChangedCore(AC.Menu m) => m.ItemsSource = MenuBuilder.BuildMenuItems(Items, this);
}

public class StatusStrip : ToolStrip
{
    public StatusStrip() { Dock = DockStyle.Bottom; }
    protected override Size DefaultSize => new(200, 22);
    public bool SizingGrip { get; set; } = true;
}

public class ToolStripDropDown : ToolStrip
{
    public ToolStripDropDown() { Visible = false; Dock = DockStyle.None; }
    internal ToolStripItem? OwnerItemInternal { get; set; }
    public ToolStripItem? OwnerItem { get => OwnerItemInternal; set => OwnerItemInternal = value; }
    public bool AutoClose { get; set; } = true;
    public bool DropShadowEnabled { get; set; } = true;
    public bool IsAutoGenerated => false;
    public new void Show() { }
    public void Show(Point screenLocation) { }
    public void Show(Control control, Point position) => MenuBuilder.ShowContextMenu(this, control, position);
    public void Show(Control control, int x, int y) => Show(control, new Point(x, y));
    public void Show(Point position, ToolStripDropDownDirection direction) { }
    public void Show(Control control, Point position, ToolStripDropDownDirection direction) => Show(control, position);
    public void Close() => MenuBuilder.CloseContextMenu(this);
    public void Close(ToolStripDropDownCloseReason reason) => Close();
    internal void RaiseOpening(CancelEventArgs e) { OnOpening(e); }
    internal void RaiseOpened() => OnOpened(EventArgs.Empty);
    internal void RaiseClosed() => OnClosed(new ToolStripDropDownClosedEventArgs(ToolStripDropDownCloseReason.CloseCalled));
    protected virtual void OnOpening(CancelEventArgs e) => Opening?.Invoke(this, e);
    protected virtual void OnOpened(EventArgs e) => Opened?.Invoke(this, e);
    protected virtual void OnClosing(ToolStripDropDownClosingEventArgs e) => Closing?.Invoke(this, e);
    protected virtual void OnClosed(ToolStripDropDownClosedEventArgs e) => Closed?.Invoke(this, e);
    public event CancelEventHandler? Opening;
    public event EventHandler? Opened;
    public event ToolStripDropDownClosingEventHandler? Closing;
    public event ToolStripDropDownClosedEventHandler? Closed;
}

public class ToolStripDropDownMenu : ToolStripDropDown
{
    public bool ShowImageMargin { get; set; } = true;
    public bool ShowCheckMargin { get; set; }
}

public class ContextMenuStrip : ToolStripDropDownMenu
{
    public ContextMenuStrip() { }
    public ContextMenuStrip(IContainer container) : this() { container.Add(this); }
    public Control? SourceControl { get; internal set; }
}

/// <summary>Builds Avalonia menus/toolbar visuals from the ToolStrip item model.</summary>
internal static class MenuBuilder
{
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ToolStripDropDown, AC.ContextMenu> s_open = new();

    public static List<AC.Control> BuildMenuItems(ToolStripItemCollection items, ToolStrip owner)
    {
        List<AC.Control> result = [];
        foreach (ToolStripItem item in items)
        {
            if (!item.VisibleSelf) continue;
            if (item is ToolStripSeparator) { result.Add(new AC.Separator()); continue; }
            AC.MenuItem mi = new()
            {
                Header = TextMetrics.ToAccessText(item.Text),
                IsEnabled = item.Enabled,
                Icon = item.Image?.AvaloniaBitmap is { } b ? new AC.Image { Source = b, Width = 16, Height = 16 } : null,
            };
            if (item is ToolStripMenuItem tmi)
            {
                if (tmi.Checked) { mi.ToggleType = AC.MenuItemToggleType.CheckBox; mi.IsChecked = true; }
                if (tmi.ShortcutKeys != Keys.None) mi.InputGesture = ToGesture(tmi.ShortcutKeys);
                else if (!string.IsNullOrEmpty(tmi.ShortcutKeyDisplayString)) mi.InputGesture = null;
            }
            if (item is ToolStripDropDownItem dd && dd.HasDropDownItems)
            {
                mi.ItemsSource = BuildMenuItems(dd.DropDownItems, owner);
                mi.SubmenuOpened += (_, _) => dd.RaiseDropDownOpening();
            }
            else
            {
                mi.Click += (_, _) => { item.PerformClick(); owner.RaiseItemClicked(item); };
            }
            result.Add(mi);
        }
        return result;
    }

    public static AC.Control BuildToolItem(ToolStrip owner, ToolStripItem item)
    {
        switch (item)
        {
            case ToolStripSeparator:
                return new AC.Border { Width = 1, Margin = new Avalonia.Thickness(3, 3), Background = new AM.SolidColorBrush(SystemColors.ControlDark.ToAvalonia()) };
            case ToolStripControlHost host:
                AC.Control n = host.Control.Native;
                host.Control.SetBoundsByLayout(new Rectangle(0, 0, host.Size.Width, 22));
                (n.Parent as AC.Panel)?.Children.Remove(n);
                n.Width = host.Size.Width; n.Height = 22;
                return n;
            case ToolStripLabel lbl:
                return new AC.TextBlock { Text = TextMetrics.StripMnemonic(lbl.Text), VerticalAlignment = VerticalAlignment.Center, Margin = new Avalonia.Thickness(4, 0), FontSize = lbl.Font.PixelSize };
            default:
                object content = item.Image?.AvaloniaBitmap is { } bmp && item.DisplayStyle != ToolStripItemDisplayStyle.Text
                    ? (item.DisplayStyle == ToolStripItemDisplayStyle.Image || string.IsNullOrEmpty(item.Text)
                        ? new AC.Image { Source = bmp, Width = 16, Height = 16 }
                        : new AC.StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, Spacing = 3, Children = { new AC.Image { Source = bmp, Width = 16, Height = 16 }, new AC.TextBlock { Text = TextMetrics.StripMnemonic(item.Text), VerticalAlignment = VerticalAlignment.Center } } })
                    : new AC.TextBlock { Text = TextMetrics.StripMnemonic(item.Text), VerticalAlignment = VerticalAlignment.Center };
                AC.Button b = new() { Content = content, IsEnabled = item.Enabled, Padding = new Avalonia.Thickness(4, 1), MinHeight = 0, Background = AM.Brushes.Transparent, BorderThickness = new Avalonia.Thickness(item is ToolStripButton { Checked: true } ? 1 : 0), FontSize = item.Font.PixelSize };
                AC.ToolTip.SetTip(b, item.ToolTipText);
                if (item is ToolStripDropDownItem dd && dd.HasDropDownItems)
                {
                    AC.MenuFlyout fly = new() { ItemsSource = BuildMenuItems(dd.DropDownItems, owner) };
                    b.Flyout = fly;
                    fly.Opening += (_, _) => dd.RaiseDropDownOpening();
                }
                else
                {
                    b.Click += (_, _) => { item.PerformClick(); owner.RaiseItemClicked(item); };
                }
                return b;
        }
    }

    public static void ShowContextMenu(ToolStripDropDown dropDown, Control control, Point position)
    {
        CancelEventArgs e = new();
        dropDown.RaiseOpening(e);
        if (e.Cancel) return;
        if (dropDown is ContextMenuStrip cms) cms.SourceControl = control;
        AC.ContextMenu menu = new() { ItemsSource = BuildMenuItems(dropDown.Items, dropDown), Placement = AC.PlacementMode.Pointer };
        menu.Closed += (_, _) => dropDown.RaiseClosed();
        s_open.AddOrUpdate(dropDown, menu);
        menu.Open(control.Native);
        dropDown.RaiseOpened();
    }

    public static void CloseContextMenu(ToolStripDropDown dropDown)
    {
        if (s_open.TryGetValue(dropDown, out AC.ContextMenu? m)) m.Close();
    }

    public static Avalonia.Input.KeyGesture? ToGesture(Keys keys)
    {
        Avalonia.Input.KeyModifiers m = Avalonia.Input.KeyModifiers.None;
        if ((keys & Keys.Control) != 0) m |= OperatingSystem.IsMacOS() ? Avalonia.Input.KeyModifiers.Meta : Avalonia.Input.KeyModifiers.Control;
        if ((keys & Keys.Shift) != 0) m |= Avalonia.Input.KeyModifiers.Shift;
        if ((keys & Keys.Alt) != 0) m |= Avalonia.Input.KeyModifiers.Alt;
        Keys code = keys & Keys.KeyCode;
        return Enum.TryParse(code.ToString(), out Avalonia.Input.Key k) ? new Avalonia.Input.KeyGesture(k, m) : null;
    }
}

/// <summary>Image list: keeps images and keys; rendering uses the images directly.</summary>
public sealed class ImageList : Component
{
    public ImageList() { Images = new ImageCollection(this); }
    public ImageList(IContainer container) : this() { container.Add(this); }
    public ImageCollection Images { get; }
    public Size ImageSize { get; set; } = new(16, 16);
    public ColorDepth ColorDepth { get; set; } = ColorDepth.Depth32Bit;
    public Color TransparentColor { get; set; }
    public ImageListStreamer? ImageStream
    {
        get => field;
        set
        {
            field = value;
            Images.Clear();
            if (value?.RawData is { } data)
            {
                try { foreach (Bitmap b in ImageListDecoder.Decode(data)) Images.Add(b); }
                catch (Exception ex) { Console.Error.WriteLine($"[shim] ImageListStreamer decode failed: {ex.Message}"); }
            }
        }
    }
    public object? Tag { get; set; }
    public IntPtr Handle => IntPtr.Zero;
    public bool HandleCreated => true;
    public void Draw(Graphics g, Point pt, int index) => g.DrawImage(Images[index], pt.X, pt.Y);
    public void Draw(Graphics g, int x, int y, int index) => g.DrawImage(Images[index], x, y);
    public void Draw(Graphics g, int x, int y, int width, int height, int index) => g.DrawImage(Images[index], x, y, width, height);

    public sealed class ImageCollection : IList
    {
        private readonly List<(string? Key, Image Image)> _items = [];
        internal ImageCollection(ImageList owner) { }
        public int Count => _items.Count;
        public bool Empty => _items.Count == 0;
        public bool IsReadOnly => false;
        public StringCollectionShim Keys => new(_items.Select(i => i.Key ?? "").ToList());
        public Image this[int index] { get => _items[index].Image; set => _items[index] = (_items[index].Key, value); }
        public Image? this[string key] => _items.FirstOrDefault(i => i.Key == key).Image;
        public void Add(Image value) => _items.Add((null, value));
        public void Add(Icon value) => _items.Add((null, value.ToBitmap()));
        public int Add(Image value, Color transparentColor) { _items.Add((null, value)); return _items.Count - 1; }
        public void Add(string key, Image image) => _items.Add((key, image));
        public void Add(string key, Icon icon) => _items.Add((key, icon.ToBitmap()));
        public void AddRange(Image[] images) { foreach (Image i in images) Add(i); }
        public int AddStrip(Image value) { Add(value); return _items.Count - 1; }
        public void Clear() => _items.Clear();
        public bool ContainsKey(string key) => _items.Any(i => i.Key == key);
        public int IndexOfKey(string key) => _items.FindIndex(i => i.Key == key);
        public void RemoveAt(int index) => _items.RemoveAt(index);
        public void RemoveByKey(string key) { int i = IndexOfKey(key); if (i >= 0) _items.RemoveAt(i); }
        public void SetKeyName(int index, string name) => _items[index] = (name, _items[index].Image);
        public IEnumerator GetEnumerator() => _items.Select(i => i.Image).GetEnumerator();
        int IList.Add(object? value) { Add((Image)value!); return _items.Count - 1; }
        bool IList.Contains(object? value) => _items.Any(i => i.Image == value);
        int IList.IndexOf(object? value) => _items.FindIndex(i => i.Image == value);
        void IList.Insert(int index, object? value) => throw new NotSupportedException();
        void IList.Remove(object? value) { int i = ((IList)this).IndexOf(value); if (i >= 0) _items.RemoveAt(i); }
        bool IList.IsFixedSize => false;
        object? IList.this[int index] { get => this[index]; set => this[index] = (Image)value!; }
        void ICollection.CopyTo(Array array, int index) { }
        bool ICollection.IsSynchronized => false;
        object ICollection.SyncRoot => this;
    }
}

public sealed class StringCollectionShim : List<string>
{
    public StringCollectionShim(List<string> items) : base(items) { }
}

/// <summary>
/// Holds the serialized Win32 image list from .resx files. TODO: decode the (RLE-compressed) ILHEAD + DIB payload;
/// for now the images are kept as raw data and the list comes up empty.
/// </summary>
[Serializable]
public sealed class ImageListStreamer : System.Runtime.Serialization.ISerializable, IDisposable
{
    private readonly byte[]? _data;
    internal ImageListStreamer() { }
    private ImageListStreamer(System.Runtime.Serialization.SerializationInfo info, System.Runtime.Serialization.StreamingContext context)
    {
        _data = info.GetValue("Data", typeof(byte[])) as byte[];
    }
    internal byte[]? RawData => _data;
    public void GetObjectData(System.Runtime.Serialization.SerializationInfo info, System.Runtime.Serialization.StreamingContext context) => info.AddValue("Data", _data);
    public void Dispose() { }
}

internal sealed class ToolStripGrip : ToolStripButton { }
